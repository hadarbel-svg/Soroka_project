using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Soroka.Core
{
    /// <summary>
    /// One open CSV file. A disk problem is reported once in the Console and never stops the game.
    /// </summary>
    public sealed class CsvFile : IDisposable
    {
        private readonly string path;
        private readonly int columnCount;
        private StreamWriter writer;

        public bool IsOpen => writer != null;

        public CsvFile(string path, params string[] columns)
        {
            this.path = path;
            columnCount = columns.Length;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite);
                // The byte order mark makes Excel read non-English patient codes correctly.
                writer = new StreamWriter(stream, new UTF8Encoding(true)) { NewLine = "\n" };
            }
            catch (Exception e)
            {
                Fail(e);
                return;
            }

            WriteRow(columns);
            Flush();
        }

        public void WriteRow(params string[] cells)
        {
            if (cells.Length != columnCount)
            {
                throw new ArgumentException($"{Path.GetFileName(path)} has {columnCount} columns but the row has {cells.Length}.");
            }
            if (writer == null) return;

            try
            {
                for (int i = 0; i < cells.Length; i++)
                {
                    if (i > 0) writer.Write(',');
                    writer.Write(Escape(cells[i]));
                }
                writer.WriteLine();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        public void Flush()
        {
            if (writer == null) return;
            try
            {
                writer.Flush();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        public void Dispose()
        {
            StreamWriter closing = writer;
            writer = null;
            if (closing == null) return;
            try
            {
                closing.Dispose();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        // Always a decimal point, whatever the language of the device.
        public static string Number(double value, int decimals) => value.ToString("F" + decimals, CultureInfo.InvariantCulture);
        public static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

        private static string Escape(string cell)
        {
            if (string.IsNullOrEmpty(cell)) return "";
            if (cell.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0) return cell;
            return "\"" + cell.Replace("\"", "\"\"") + "\"";
        }

        private void Fail(Exception e)
        {
            StreamWriter broken = writer;
            writer = null;
            Debug.LogError($"[CsvFile] Cannot write {path}. This file stops here, the game continues. {e.Message}");
            try
            {
                broken?.Dispose();
            }
            catch (Exception)
            {
                // Already reported above.
            }
        }
    }
}
