using System;
using System.IO;

namespace PCShopEmpire3D.Save
{
    internal interface ISaveFileSystem
    {
        IDisposable AcquireLock(string path);
        bool Exists(string path);
        byte[] ReadBounded(string path, int maximumBytes);
        void WriteNewDurable(string path, byte[] bytes);
        void Publish(string temporary, string active, string previous, bool replace);
        void DeleteTemporary(string path);
    }

    internal sealed class SaveFileTooLargeException : IOException { }

    /// <summary>Local same-directory adapter. No delete-then-move fallback and no implicit repair.</summary>
    internal sealed class LocalSaveFileSystem : ISaveFileSystem
    {
        public IDisposable AcquireLock(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            RejectLinkedFile(path);
            // Keep the lock inode: deleting it after closing permits two independent concurrent locks.
            return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }

        public bool Exists(string path)
        {
            try
            {
                FileAttributes attributes = File.GetAttributes(path);
                if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                    throw new IOException("Save target is not a regular file.");
                return true;
            }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
        }

        public byte[] ReadBounded(string path, int maximumBytes)
        {
            RejectLinkedFile(path);
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                return ReadBounded(stream, maximumBytes);
        }

        internal static byte[] ReadBounded(Stream stream, int maximumBytes)
        {
            // External writers may ignore our lease: never allocate from a second length observation.
            long length = stream.Length;
            if (length < 0 || length > maximumBytes || length > int.MaxValue) throw new SaveFileTooLargeException();
            var bytes = new byte[checked((int)length)];
            int offset = 0;
            while (offset < bytes.Length)
            {
                int count = stream.Read(bytes, offset, bytes.Length - offset);
                if (count == 0) throw new EndOfStreamException();
                offset += count;
            }
            if (stream.ReadByte() != -1) throw new IOException("Save changed while reading.");
            return bytes;
        }

        public void WriteNewDurable(string path, byte[] bytes)
        {
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        public void Publish(string temporary, string active, string previous, bool replace)
        {
            RejectLinkedFile(active);
            RejectLinkedFile(previous);
            if (replace) File.Replace(temporary, active, previous, false);
            else File.Move(temporary, active);
        }

        public void DeleteTemporary(string path) => File.Delete(path);

        private static void RejectLinkedFile(string path)
        {
            try
            {
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Linked save files are not supported.");
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
    }
}
