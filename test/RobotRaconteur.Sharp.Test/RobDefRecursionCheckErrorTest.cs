using System;
using System.Collections.Generic;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-V140-32): VerifyStructure_check_recursion walks the pods a pod uses before they are
    // verified themselves. When such a pod has a structure field, the walk threw InternalErrorException with an
    // empty message instead of a verify error with a location
    // cSpell: ignore recursionerror
    public static class RobDefRecursionCheckErrorTest
    {
        static Exception VerifyError(string body)
        {
            var def = new ServiceDefinition();
            def.FromString("service example.recursionerror\n\nstdver 0.10\n\n" + body);
            try
            {
                ServiceDefinitionUtil.VerifyServiceDefinitions(new Dictionary<string, ServiceDefinition> { { def.Name, def } });
            }
            catch (Exception e)
            {
                return e;
            }
            return null;
        }

        public static void RunTestRecursionCheckError()
        {
            string[] defs = {
                "pod A\nfield B b\nend\npod B\nfield S s\nend\nstruct S\nfield double x\nend\n",
                "pod B\nfield S s\nend\npod A\nfield B b\nend\nstruct S\nfield double x\nend\n",
                "enum E\na = 1\nend\npod A\nfield B[2] b\nend\npod B\nfield E e\nend\n",
            };
            foreach (var d in defs)
            {
                var e = VerifyError(d);
                if (!(e is ServiceDefinitionVerifyException))
                {
                    Console.WriteLine("Unexpected error for " + d + ": " + (e == null ? "none" : e.GetType().Name + ": " + e.Message));
                }
                RRAssert.IsTrue(e is ServiceDefinitionVerifyException);
                RRAssert.IsTrue(e.Message.Length > 0);
            }
            Console.WriteLine("RobDefRecursionCheckErrorTest.RunTestRecursionCheckError passed");
        }
    }
}
