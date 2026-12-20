using System;
using System.Collections.Generic;
using System.IO;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
#else
using System.Runtime.InteropServices;
using System.Text;
#endif

namespace VRBoxing.Khoa.Storage
{
    // One short-lived connection per menu operation or completed match.
    // Values always go through parameters. No SQL is constructed from a player name.
    internal sealed class SqliteSession : IDisposable
    {
        public SqliteSession(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                using (var sqlite = new AndroidJavaClass("android.database.sqlite.SQLiteDatabase"))
                    db = sqlite.CallStatic<AndroidJavaObject>("openOrCreateDatabase", path, null);
                db.Call("setForeignKeyConstraintsEnabled", true);
#else
                Check(sqlite3_open(Bytes(path), out db));
                Check(sqlite3_busy_timeout(db, 1200));
                Execute("PRAGMA foreign_keys = ON");
#endif
            }
            catch { Dispose(); throw; }
        }

        public void Transaction(Action write)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            db.Call("beginTransaction");
            try { write(); db.Call("setTransactionSuccessful"); }
            finally { db.Call("endTransaction"); }
#else
            Execute("BEGIN IMMEDIATE");
            try { write(); Execute("COMMIT"); }
            catch
            {
                try { Execute("ROLLBACK"); } catch { /* original error is more informative */ }
                throw;
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject db;

        public void Execute(string sql, params string[] values)
        {
            if (values.Length == 0) db.Call("execSQL", sql);
            else db.Call("execSQL", sql, values);
        }

        public List<string[]> Query(string sql, params string[] values)
        {
            var rows = new List<string[]>();
            using (var cursor = db.Call<AndroidJavaObject>("rawQuery", sql, values))
            {
                try
                {
                    int count = cursor.Call<int>("getColumnCount");
                    while (cursor.Call<bool>("moveToNext"))
                    {
                        var row = new string[count];
                        for (int i = 0; i < count; i++) row[i] = cursor.Call<string>("getString", i);
                        rows.Add(row);
                    }
                }
                finally { cursor.Call("close"); }
            }
            return rows;
        }

        public void Dispose()
        {
            if (db == null) return;
            try { db.Call("close"); }
            finally { db.Dispose(); db = null; }
        }
#else
#if UNITY_EDITOR_LINUX || UNITY_STANDALONE_LINUX || XIMI_LINUX_TEST
        private const string Library = "libsqlite3.so.0";
#elif UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        private const string Library = "libsqlite3.dylib";
#else
        private const string Library = "sqlite3";
#endif
        private IntPtr db;
        private static readonly IntPtr Transient = new IntPtr(-1);
        private static byte[] Bytes(string s) => Encoding.UTF8.GetBytes(s + "\0");

        private static string ReadUtf8(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero) return "";
            int n = 0;
            while (Marshal.ReadByte(ptr, n) != 0) n++;
            var bytes = new byte[n];
            Marshal.Copy(ptr, bytes, 0, n);
            return Encoding.UTF8.GetString(bytes);
        }

        private void Check(int result)
        {
            if (result == 0) return;
            string reason = db == IntPtr.Zero ? "Cannot open database" : ReadUtf8(sqlite3_errmsg(db));
            throw new IOException("SQLite " + result + " – " + reason);
        }

        public void Execute(string sql, params string[] values) => Run(sql, values, null);

        public List<string[]> Query(string sql, params string[] values)
        {
            var rows = new List<string[]>();
            Run(sql, values, rows);
            return rows;
        }

        private void Run(string sql, string[] values, List<string[]> rows)
        {
            Check(sqlite3_prepare_v2(db, Bytes(sql), -1, out var stmt, IntPtr.Zero));
            try
            {
                if (sqlite3_bind_parameter_count(stmt) != values.Length)
                    throw new ArgumentException("Incorrect number of SQL parameters");
                for (int i = 0; i < values.Length; i++)
                    Check(sqlite3_bind_text(stmt, i + 1, Bytes(values[i]), -1, Transient));
                int result;
                while ((result = sqlite3_step(stmt)) == 100)
                {
                    if (rows == null) continue;
                    var row = new string[sqlite3_column_count(stmt)];
                    for (int i = 0; i < row.Length; i++) row[i] = ReadUtf8(sqlite3_column_text(stmt, i));
                    rows.Add(row);
                }
                if (result != 101) Check(result);
            }
            finally { sqlite3_finalize(stmt); }
        }

        public void Dispose()
        {
            if (db != IntPtr.Zero) { sqlite3_close(db); db = IntPtr.Zero; }
        }

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_open(byte[] path, out IntPtr conn);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_close(IntPtr conn);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sqlite3_errmsg(IntPtr conn);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_busy_timeout(IntPtr conn, int ms);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_prepare_v2(IntPtr conn, byte[] query, int n, out IntPtr stmt, IntPtr tail);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_bind_parameter_count(IntPtr stmt);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_bind_text(IntPtr stmt, int pos, byte[] data, int n, IntPtr destructor);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_step(IntPtr stmt);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_column_count(IntPtr stmt);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sqlite3_column_text(IntPtr stmt, int col);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_finalize(IntPtr stmt);
#endif
    }
}
