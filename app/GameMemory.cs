using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Inspector
{
    /// <summary>One managed class as the running game describes it: its name and where each field sits.</summary>
    internal sealed class ClassInfo
    {
        public ulong Ptr;
        public string Name = "";
        public string Namespace = "";
        public ulong ElementClass;
        public uint ElementSize;
        /// <summary>Instance fields of this class and every parent, by name.</summary>
        public Dictionary<string, FieldSlot> Fields = new Dictionary<string, FieldSlot>();
    }

    internal struct FieldSlot
    {
        public int Offset;
        /// <summary>The IL2CPP type code: 2 bool, 8 int, 0x0D double, 0x0E string, 0x12 class...</summary>
        public byte Type;
    }

    /// <summary>
    /// Read-only access to the running game's objects.
    ///
    /// Papers, Please is a Unity IL2CPP build. Nothing is injected and nothing is written: this
    /// opens the process for reading only, finds the one HostUnity object, and from there every
    /// object describes itself - its header points at its class, and the class lists its fields
    /// by name with their offsets. So no offset is hardcoded for the game's own classes, and a
    /// game update that reorders fields does not break the reader.
    /// </summary>
    internal sealed class GameMemory : IDisposable
    {
        private const uint ProcessQueryInformation = 0x0400;
        private const uint ProcessVmRead = 0x0010;
        private const uint MemCommit = 0x1000;
        private const uint MemPrivate = 0x20000;

        // Il2CppClass layout for Unity 2020.3 (metadata version 27).
        private const int ClassName = 0x10;
        private const int ClassNamespace = 0x18;
        private const int ClassElementClass = 0x40;
        private const int ClassParent = 0x58;
        private const int ClassSelf = 0x78;
        private const int ClassFields = 0x80;
        private const int ClassElementSize = 0x100;
        private const int ClassFieldCount = 0x120;
        private const int FieldInfoSize = 32;

        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryBasicInformation
        {
            public ulong BaseAddress;
            public ulong AllocationBase;
            public uint AllocationProtect;
            public uint Alignment1;
            public ulong RegionSize;
            public uint State;
            public uint Protect;
            public uint Type;
            public uint Alignment2;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(IntPtr process, UIntPtr address, byte[] buffer, UIntPtr size, out UIntPtr read);

        [DllImport("kernel32.dll")]
        private static extern UIntPtr VirtualQueryEx(IntPtr process, UIntPtr address, out MemoryBasicInformation info, UIntPtr length);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        private IntPtr handle;
        private readonly Process process;
        private readonly Dictionary<ulong, ClassInfo> classes = new Dictionary<ulong, ClassInfo>();
        private readonly byte[] scratch8 = new byte[8];

        /// <summary>The HostUnity object: the root everything else hangs off.</summary>
        public ulong Host { get; private set; }

        public int ProcessId { get { return process.Id; } }

        private GameMemory(Process process, IntPtr handle)
        {
            this.process = process;
            this.handle = handle;
        }

        public bool Alive
        {
            get
            {
                try { return !process.HasExited; }
                catch (InvalidOperationException) { return false; }
                catch (System.ComponentModel.Win32Exception) { return false; }
            }
        }

        public void Dispose()
        {
            if (handle != IntPtr.Zero) CloseHandle(handle);
            handle = IntPtr.Zero;
            process.Dispose();
        }

        /// <summary>
        /// Finds the game and its root object. Returns null with a reason when the game is not
        /// running or has not finished starting; the caller simply tries again later.
        /// </summary>
        public static GameMemory Attach(out string why)
        {
            why = "Papers, Please is not running";
            Process[] found = Process.GetProcessesByName("PapersPlease");
            if (found.Length == 0) return null;
            Process process = found[0];
            for (int i = 1; i < found.Length; i++) found[i].Dispose();

            string exe;
            try { exe = process.MainModule.FileName; }
            catch (Exception e)
            {
                why = "cannot inspect the game process (" + e.Message + ")";
                process.Dispose();
                return null;
            }

            IntPtr handle = OpenProcess(ProcessQueryInformation | ProcessVmRead, false, process.Id);
            if (handle == IntPtr.Zero)
            {
                why = "cannot open the game process for reading";
                process.Dispose();
                return null;
            }

            GameMemory memory = new GameMemory(process, handle);
            try
            {
                if (memory.FindHost(exe, out why)) return memory;
            }
            catch (IOException e) { why = e.Message; }
            memory.Dispose();
            return null;
        }

        private bool FindHost(string exe, out string why)
        {
            string metadataPath = Path.Combine(Path.GetDirectoryName(exe) ?? "", "PapersPlease_Data", "il2cpp_data", "Metadata", "global-metadata.dat");
            if (!File.Exists(metadataPath)) { why = "the game's metadata file was not found"; return false; }
            byte[] metadata = File.ReadAllBytes(metadataPath);
            if (metadata.Length < 64 || BitConverter.ToUInt32(metadata, 0) != 0xFAB11BAF) { why = "unrecognised metadata file"; return false; }

            // The class name sits in the metadata's string table. The game maps the same file,
            // so the name's address in the process is the mapping's base plus the same offset.
            int stringsStart = BitConverter.ToInt32(metadata, 24);
            int stringsSize = BitConverter.ToInt32(metadata, 28);
            int nameOffset = IndexOf(metadata, Encoding.ASCII.GetBytes("\0HostUnity\0"), stringsStart, stringsStart + stringsSize);
            if (nameOffset < 0) { why = "this build of the game has no HostUnity class"; return false; }
            nameOffset++;

            List<Region> regions = Regions();
            byte[] head = new byte[8];
            System.Array.Copy(metadata, head, 8);
            byte[] expectedName = Encoding.ASCII.GetBytes("HostUnity\0");
            List<ulong> bases = new List<ulong>();
            foreach (Region r in regions)
            {
                byte[] start = Read(r.Base, 8);
                if (start == null || !Same(start, head)) continue;
                byte[] name = Read(r.Base + (ulong)nameOffset, expectedName.Length);
                if (name != null && Same(name, expectedName)) bases.Add(r.Base);
            }
            if (bases.Count == 0) { why = "the game is still starting"; return false; }

            ulong hostClass = 0;
            foreach (ulong metadataBase in bases)
            {
                ulong nameAddress = metadataBase + (ulong)nameOffset;
                foreach (ulong hit in Scan(regions, nameAddress, false))
                {
                    ulong candidate = hit - ClassName;
                    if (U64(candidate + ClassSelf) == candidate) { hostClass = candidate; break; }
                }
                if (hostClass != 0) break;
            }
            if (hostClass == 0) { why = "the game is still starting"; return false; }

            foreach (ulong hit in Scan(regions, hostClass, true))
            {
                if (hit == hostClass + ClassSelf) continue;
                ulong game = Ref(hit, "game");
                if (game == 0) continue;
                string gameClass = ClassNameOf(game);
                if (gameClass == "Game") { Host = hit; why = ""; return true; }
            }
            why = "the game is still starting";
            return false;
        }

        private struct Region
        {
            public ulong Base;
            public ulong Size;
            public bool Private;
        }

        private List<Region> Regions()
        {
            List<Region> list = new List<Region>();
            ulong address = 0;
            MemoryBasicInformation info;
            UIntPtr infoSize = (UIntPtr)(uint)Marshal.SizeOf(typeof(MemoryBasicInformation));
            while (address < 0x7FFFFFFF0000UL && VirtualQueryEx(handle, (UIntPtr)address, out info, infoSize) != UIntPtr.Zero)
            {
                bool readable = (info.Protect & 0xEE) != 0 && (info.Protect & 0x101) == 0;
                if (info.State == MemCommit && readable)
                {
                    Region r;
                    r.Base = info.BaseAddress;
                    r.Size = info.RegionSize;
                    r.Private = info.Type == MemPrivate;
                    list.Add(r);
                }
                ulong next = info.BaseAddress + info.RegionSize;
                if (next <= address) break;
                address = next;
            }
            return list;
        }

        /// <summary>Every 8-aligned address holding the given pointer value.</summary>
        private IEnumerable<ulong> Scan(List<Region> regions, ulong needle, bool privateOnly)
        {
            const int Chunk = 1 << 22;
            byte[] buffer = new byte[Chunk];
            foreach (Region r in regions)
            {
                if (privateOnly && !r.Private) continue;
                ulong offset = 0;
                while (offset < r.Size)
                {
                    int count = (int)Math.Min((ulong)Chunk, r.Size - offset);
                    UIntPtr got;
                    if (ReadProcessMemory(handle, (UIntPtr)(r.Base + offset), buffer, (UIntPtr)(uint)count, out got) && (int)got.ToUInt64() == count)
                    {
                        int limit = count - 8;
                        for (int i = 0; i <= limit; i += 8)
                        {
                            if (BitConverter.ToUInt64(buffer, i) == needle) yield return r.Base + offset + (ulong)i;
                        }
                    }
                    offset += (ulong)count;
                }
            }
        }

        private static int IndexOf(byte[] haystack, byte[] needle, int from, int to)
        {
            int last = Math.Min(to, haystack.Length) - needle.Length;
            for (int i = Math.Max(0, from); i <= last; i++)
            {
                int j = 0;
                while (j < needle.Length && haystack[i + j] == needle[j]) j++;
                if (j == needle.Length) return i;
            }
            return -1;
        }

        private static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // ---- raw reads: a failed read is zero or null, never an exception ----

        public byte[] Read(ulong address, int count)
        {
            if (address < 0x10000 || count <= 0 || count > (1 << 26)) return null;
            byte[] buffer = new byte[count];
            UIntPtr got;
            if (!ReadProcessMemory(handle, (UIntPtr)address, buffer, (UIntPtr)(uint)count, out got) || (int)got.ToUInt64() != count) return null;
            return buffer;
        }

        public ulong U64(ulong address)
        {
            if (address < 0x10000) return 0;
            UIntPtr got;
            if (!ReadProcessMemory(handle, (UIntPtr)address, scratch8, (UIntPtr)8u, out got) || got.ToUInt64() != 8) return 0;
            return BitConverter.ToUInt64(scratch8, 0);
        }

        public int I32(ulong address)
        {
            byte[] b = Read(address, 4);
            return b == null ? 0 : BitConverter.ToInt32(b, 0);
        }

        public double F64(ulong address)
        {
            byte[] b = Read(address, 8);
            return b == null ? 0 : BitConverter.ToDouble(b, 0);
        }

        private string CString(ulong address)
        {
            if (address == 0) return "";
            // Names are short; a read that runs off the end of a page falls back to a shorter one.
            for (int size = 96; size >= 1; size /= 2)
            {
                byte[] b = Read(address, size);
                if (b == null) continue;
                int end = System.Array.IndexOf(b, (byte)0);
                if (end < 0) end = b.Length;
                return Encoding.UTF8.GetString(b, 0, end);
            }
            return "";
        }

        // ---- classes and objects ----

        private ClassInfo ClassAt(ulong klass)
        {
            ClassInfo info;
            if (classes.TryGetValue(klass, out info)) return info;
            if (klass == 0 || U64(klass + ClassSelf) != klass) return null;

            info = new ClassInfo();
            info.Ptr = klass;
            info.Name = CString(U64(klass + ClassName));
            info.Namespace = CString(U64(klass + ClassNamespace));
            info.ElementClass = U64(klass + ClassElementClass);
            byte[] sizes = Read(klass + ClassElementSize, 4);
            info.ElementSize = sizes == null ? 8u : BitConverter.ToUInt32(sizes, 0);

            ulong walk = klass;
            for (int depth = 0; walk != 0 && depth < 16; depth++)
            {
                byte[] countBytes = Read(walk + ClassFieldCount, 2);
                int count = countBytes == null ? 0 : BitConverter.ToUInt16(countBytes, 0);
                ulong fields = U64(walk + ClassFields);
                if (fields != 0 && count > 0 && count < 512)
                {
                    byte[] raw = Read(fields, count * FieldInfoSize);
                    if (raw != null)
                    {
                        for (int i = 0; i < count; i++)
                        {
                            ulong namePtr = BitConverter.ToUInt64(raw, i * FieldInfoSize);
                            ulong typePtr = BitConverter.ToUInt64(raw, i * FieldInfoSize + 8);
                            int offset = BitConverter.ToInt32(raw, i * FieldInfoSize + 24);
                            byte[] type = Read(typePtr, 12);
                            if (type == null) continue;
                            bool isStatic = (BitConverter.ToUInt16(type, 8) & 0x10) != 0;
                            if (isStatic) continue;
                            string name = CString(namePtr);
                            if (name.Length == 0 || info.Fields.ContainsKey(name)) continue;
                            FieldSlot slot;
                            slot.Offset = offset;
                            slot.Type = type[10];
                            info.Fields[name] = slot;
                        }
                    }
                }
                walk = U64(walk + ClassParent);
            }
            classes[klass] = info;
            return info;
        }

        public ClassInfo ClassOf(ulong obj)
        {
            return obj == 0 ? null : ClassAt(U64(obj));
        }

        public string ClassNameOf(ulong obj)
        {
            ClassInfo c = ClassOf(obj);
            return c == null ? "" : c.Name;
        }

        private bool Slot(ulong obj, string field, out FieldSlot slot)
        {
            slot = default(FieldSlot);
            ClassInfo c = ClassOf(obj);
            return c != null && c.Fields.TryGetValue(field, out slot);
        }

        /// <summary>A field that holds another object.</summary>
        public ulong Ref(ulong obj, string field)
        {
            FieldSlot slot;
            if (!Slot(obj, field, out slot)) return 0;
            // Value types are not references; reading one as a pointer would send us anywhere.
            if (slot.Type >= 0x02 && slot.Type <= 0x0D) return 0;
            return U64(obj + (ulong)slot.Offset);
        }

        public string Str(ulong obj, string field)
        {
            FieldSlot slot;
            if (!Slot(obj, field, out slot) || slot.Type != 0x0E) return null;
            return ManagedString(U64(obj + (ulong)slot.Offset));
        }

        public int Int(ulong obj, string field)
        {
            FieldSlot slot;
            if (!Slot(obj, field, out slot)) return 0;
            if (slot.Type == 0x08 || slot.Type == 0x09) return I32(obj + (ulong)slot.Offset);
            if (slot.Type == 0x0D) return (int)F64(obj + (ulong)slot.Offset);
            return 0;
        }

        public double Dbl(ulong obj, string field)
        {
            FieldSlot slot;
            if (!Slot(obj, field, out slot)) return 0;
            if (slot.Type == 0x0D) return F64(obj + (ulong)slot.Offset);
            if (slot.Type == 0x08) return I32(obj + (ulong)slot.Offset);
            if (slot.Type == 0x0C)
            {
                byte[] b = Read(obj + (ulong)slot.Offset, 4);
                return b == null ? 0 : BitConverter.ToSingle(b, 0);
            }
            return 0;
        }

        public bool Bool(ulong obj, string field)
        {
            FieldSlot slot;
            if (!Slot(obj, field, out slot) || slot.Type != 0x02) return false;
            byte[] b = Read(obj + (ulong)slot.Offset, 1);
            return b != null && b[0] != 0;
        }

        public bool HasField(ulong obj, string field)
        {
            FieldSlot slot;
            return Slot(obj, field, out slot);
        }

        /// <summary>Every plain-valued field of an object, as text. For diagnostics and face signatures.</summary>
        public Dictionary<string, string> PlainFields(ulong obj)
        {
            Dictionary<string, string> result = new Dictionary<string, string>();
            ClassInfo c = ClassOf(obj);
            if (c == null) return result;
            foreach (KeyValuePair<string, FieldSlot> f in c.Fields)
            {
                ulong at = obj + (ulong)f.Value.Offset;
                switch (f.Value.Type)
                {
                    case 0x02: result[f.Key] = Bool(obj, f.Key) ? "true" : "false"; break;
                    case 0x08: case 0x09: result[f.Key] = I32(at).ToString(System.Globalization.CultureInfo.InvariantCulture); break;
                    case 0x0D: result[f.Key] = F64(at).ToString("R", System.Globalization.CultureInfo.InvariantCulture); break;
                    case 0x0E: result[f.Key] = ManagedString(U64(at)) ?? ""; break;
                }
            }
            return result;
        }

        public string ManagedString(ulong str)
        {
            if (str == 0) return null;
            int length = I32(str + 0x10);
            if (length < 0 || length > 100000) return null;
            if (length == 0) return "";
            byte[] chars = Read(str + 0x14, length * 2);
            return chars == null ? null : Encoding.Unicode.GetString(chars);
        }

        /// <summary>The raw elements of a Haxe Array: pointers for object arrays, values otherwise.</summary>
        public List<ulong> Array(ulong array)
        {
            List<ulong> result = new List<ulong>();
            if (array == 0) return result;
            int length = Int(array, "length");
            ulong native = Ref(array, "__a");
            if (native == 0 || length <= 0) return result;
            ClassInfo c = ClassOf(native);
            int elementSize = c == null ? 8 : (int)c.ElementSize;
            if (elementSize != 1 && elementSize != 4 && elementSize != 8) return result;
            ulong capacity = U64(native + 0x18);
            length = (int)Math.Min((ulong)Math.Min(length, 20000), capacity);
            byte[] raw = Read(native + 0x20, length * elementSize);
            if (raw == null) return result;
            for (int i = 0; i < length; i++) result.Add(Element(raw, i, elementSize));
            return result;
        }

        public List<string> StringArray(ulong array)
        {
            List<string> result = new List<string>();
            foreach (ulong p in Array(array))
            {
                string s = ManagedString(p);
                if (s != null) result.Add(s);
            }
            return result;
        }

        /// <summary>A haxe.ds.StringMap as key to raw value (a pointer for object maps).</summary>
        public Dictionary<string, ulong> StringMap(ulong map)
        {
            Dictionary<string, ulong> result = new Dictionary<string, ulong>();
            if (map == 0) return result;
            int buckets = Int(map, "nBuckets");
            ulong hashes = Ref(map, "hashes");
            ulong keys = Ref(map, "_keys");
            ulong vals = Ref(map, "vals");
            if (buckets <= 0 || buckets > (1 << 20) || hashes == 0 || keys == 0 || vals == 0) return result;

            ClassInfo valueArray = ClassOf(vals);
            int valueSize = valueArray == null ? 8 : (int)valueArray.ElementSize;
            if (valueSize != 1 && valueSize != 4 && valueSize != 8) return result;
            byte[] hashRaw = Read(hashes + 0x20, buckets * 4);
            byte[] keyRaw = Read(keys + 0x20, buckets * 8);
            byte[] valueRaw = Read(vals + 0x20, buckets * valueSize);
            if (hashRaw == null || keyRaw == null || valueRaw == null) return result;

            for (int i = 0; i < buckets; i++)
            {
                // 0 is an empty bucket and 1 a deleted one.
                if (BitConverter.ToUInt32(hashRaw, i * 4) < 2) continue;
                string key = ManagedString(BitConverter.ToUInt64(keyRaw, i * 8));
                if (key == null) continue;
                result[key] = Element(valueRaw, i, valueSize);
            }
            return result;
        }

        private static ulong Element(byte[] raw, int index, int size)
        {
            if (size == 8) return BitConverter.ToUInt64(raw, index * 8);
            if (size == 4) return BitConverter.ToUInt32(raw, index * 4);
            return raw[index];
        }
    }
}
