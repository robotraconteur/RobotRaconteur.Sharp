using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Both ObjectTypeName handlers (node special request and client connection) must return objectimplements,
    // with implemented objects from the same service definition fully qualified. obj3 implements obj1 and obj2,
    // which are declared without a service name. Clients compare the list with a fully qualified type name.
    public static class ObjectTypeNameImplementsTest
    {
        static List<string> GetImplements(RobotRaconteurNode node, MessageEntry ret)
        {
            if (!ret.TryFindElement("objectimplements", out var el))
                return new List<string>();
            return (List<string>)node.UnpackListType<string>(el.CastDataToNestedList(DataTypes.list_t), null);
        }

        static Message RoundTrip(Message m)
        {
            uint size = m.ComputeSize();
            var buf = new byte[size];
            using (var w = new ArrayBinaryWriter(new MemoryStream(buf), (int)size))
            {
                m.Write(w);
            }
            var m2 = new Message();
            using (var r = new ArrayBinaryReader(new MemoryStream(buf), (int)size))
            {
                m2.Read(r);
            }
            return m2;
        }

        public static async Task RunTestObjectTypeNameImplements()
        {
            var expected = new List<string> { "com.robotraconteur.testing.TestService3.obj1",
                                              "com.robotraconteur.testing.TestService3.obj2" };

            using (var nodes = new TestNodeConfig("testprog", true, false, false))
            {
                nodes.node.RegisterService("ObjectTypeNameImplements", "com.robotraconteur.testing.TestService3",
                                           new com.robotraconteur.testing.TestService3.obj3_default_impl());

                var m = new Message();
                m.header = new MessageHeader();
                m.header.ReceiverNodeID = NodeID.Any;
                m.header.SenderNodeID = NodeID.NewUniqueID();
                var e = new MessageEntry(MessageEntryType.ObjectTypeName, "");
                e.ServicePath = "ObjectTypeNameImplements";
                m.entries.Add(e);
                // Serialize the reply as a transport would before the client reads it
                var node_ret = RoundTrip(await nodes.node.SpecialRequest(m, uint.MaxValue));
                RRAssert.IsTrue(node_ret != null);
                RRAssert.AreEqual(node_ret.entries.Count, 1);
                RRAssert.AreEqual(node_ret.entries[0].Error, MessageErrorType.None);
                RRAssert.IsTrue(GetImplements(nodes.node, node_ret.entries[0]).SequenceEqual(expected));

                var obj = (ServiceStub)await nodes.client_node.ConnectService(
                    nodes.GetServiceUrl("ObjectTypeNameImplements"));
                var e2 = new MessageEntry(MessageEntryType.ObjectTypeName, "");
                e2.ServicePath = "ObjectTypeNameImplements";
                var client_ret = await obj.ProcessRequest(e2, CancellationToken.None);
                RRAssert.AreEqual(client_ret.FindElement("objecttype").CastDataToString(),
                                  "com.robotraconteur.testing.TestService3.obj3");
                RRAssert.IsTrue(GetImplements(nodes.client_node, client_ret).SequenceEqual(expected));

                await nodes.client_node.DisconnectService(obj);
                nodes.node.CloseService("ObjectTypeNameImplements");
            }
            Console.WriteLine("ObjectTypeNameImplementsTest passed");
        }
    }
}
