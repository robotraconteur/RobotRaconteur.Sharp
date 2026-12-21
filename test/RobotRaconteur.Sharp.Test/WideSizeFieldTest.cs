using System;
using System.Collections.Generic;
using System.IO;
using RobotRaconteurSharp;

namespace RobotRaconteurTest
{
    // Message 4 size fields (HeaderLength, EntrySize, ElementSize) are uint_x values that count their own bytes.
    // Writers may encode them wider than the minimum, for example to reserve space for the size and fill it in
    // after the contents are written. The reader must use the number of bytes actually read, not the minimum width
    // of the value.
    public static class WideSizeFieldTest
    {
        // Append a uint_x of value v using exactly width bytes (1, 3 or 5)
        static void AppendUintX(List<byte> buf, uint v, int width)
        {
            switch (width)
            {
                case 1:
                    buf.Add((byte)v);
                    break;
                case 3:
                    buf.Add(253);
                    buf.Add((byte)v);
                    buf.Add((byte)(v >> 8));
                    break;
                case 5:
                    buf.Add(254);
                    AppendUInt32(buf, v);
                    break;
                default:
                    throw new ArgumentException("Invalid uint_x width");
            }
        }

        static void AppendUInt16(List<byte> buf, ushort v)
        {
            buf.Add((byte)v);
            buf.Add((byte)(v >> 8));
        }

        static void AppendUInt32(List<byte> buf, uint v)
        {
            for (int i = 0; i < 4; i++)
            {
                buf.Add((byte)(v >> (8 * i)));
            }
        }

        static void AppendString(List<byte> buf, string s)
        {
            AppendUintX(buf, (uint)s.Length, 1);
            foreach (char c in s)
            {
                buf.Add((byte)c);
            }
        }

        // FunctionCallReq "f" with one int32 element "a" = 42, with each size field written at the given width.
        // A nonzero override replaces the correct size value.
        static byte[] BuildMessage(int header_width, int entry_width, int element_width, uint header_override = 0,
                                   uint entry_override = 0, uint element_override = 0)
        {
            var element_body = new List<byte>();
            element_body.Add((byte)MessageElementFlags.ElementNameStr);
            AppendString(element_body, "a");
            AppendUInt16(element_body, (ushort)DataTypes.int32_t);
            AppendUintX(element_body, 1, 1);
            AppendUInt32(element_body, 42);

            var element = new List<byte>();
            uint element_size = (uint)(element_width + element_body.Count);
            AppendUintX(element, element_override != 0 ? element_override : element_size, element_width);
            element.AddRange(element_body);

            var entry_body = new List<byte>();
            entry_body.Add((byte)MessageEntryFlags.MemberNameStr);
            AppendUInt16(entry_body, (ushort)MessageEntryType.FunctionCallReq);
            AppendString(entry_body, "f");
            AppendUintX(entry_body, 1, 1);
            entry_body.AddRange(element);

            var entry = new List<byte>();
            uint entry_size = (uint)(entry_width + entry_body.Count);
            AppendUintX(entry, entry_override != 0 ? entry_override : entry_size, entry_width);
            entry.AddRange(entry_body);

            // Magic, MessageSize, MessageVersion, HeaderLength, MessageFlags (no optional header fields, one entry)
            uint header_size = (uint)(4 + 4 + 2 + header_width + 1);
            uint message_size = (uint)(header_size + entry.Count);

            var buf = new List<byte>();
            buf.AddRange(new byte[] { (byte)'R', (byte)'R', (byte)'A', (byte)'C' });
            AppendUInt32(buf, message_size);
            AppendUInt16(buf, 4);
            AppendUintX(buf, header_override != 0 ? header_override : header_size, header_width);
            buf.Add(0);
            buf.AddRange(entry);
            return buf.ToArray();
        }

        static Message Read(byte[] buf)
        {
            using (var r = new ArrayBinaryReader(new MemoryStream(buf), buf.Length))
            {
                var m = new Message();
                m.Read4(r);
                RRAssert.AreEqual(r.Position, (uint)buf.Length);
                return m;
            }
        }

        static readonly int[] widths = { 1, 3, 5 };

        public static void TestWideSizeFields()
        {
            foreach (int h in widths)
                foreach (int en in widths)
                    foreach (int el in widths)
                    {
                        byte[] buf = BuildMessage(h, en, el);
                        Message m;
                        try
                        {
                            m = Read(buf);
                        }
                        catch (Exception e)
                        {
                            throw new Exception(
                                $"Read failed with header {h} entry {en} element {el} byte size fields: {e.Message}", e);
                        }
                        RRAssert.AreEqual(m.header.MessageSize, (uint)buf.Length);
                        RRAssert.AreEqual(m.entries.Count, 1);
                        MessageEntry e1 = m.entries[0];
                        RRAssert.AreEqual(e1.EntryType, MessageEntryType.FunctionCallReq);
                        RRAssert.AreEqual(e1.MemberName, "f");
                        RRAssert.AreEqual(e1.elements.Count, 1);
                        MessageElement el1 = e1.elements[0];
                        RRAssert.AreEqual(el1.ElementName, "a");
                        RRAssert.AreEqual(el1.ElementType, DataTypes.int32_t);
                        RRAssert.AreEqual(el1.CastData<int[]>()[0], 42);
                    }
            Console.WriteLine("WideSizeFieldTest.TestWideSizeFields passed");
        }

        // A size smaller than the bytes already read for it must be rejected, not wrap around
        public static void TestSizeSmallerThanOwnField()
        {
            var bufs = new List<byte[]> { BuildMessage(5, 5, 5, header_override: 12),
                                          BuildMessage(5, 5, 5, entry_override: 3),
                                          BuildMessage(5, 5, 5, element_override: 3) };
            foreach (var buf in bufs)
            {
                Exception err = null;
                try
                {
                    Read(buf);
                }
                catch (Exception e)
                {
                    err = e;
                }
                RRAssert.IsTrue(err is ProtocolException);
            }
            Console.WriteLine("WideSizeFieldTest.TestSizeSmallerThanOwnField passed");
        }
    }
}
