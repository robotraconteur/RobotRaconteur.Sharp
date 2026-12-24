using System;
using System.Collections.Generic;
using System.Linq;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-V140-28): TypeDefinition.ToString wrote a fixed array of length zero (double[0]) as
    // double[], which reads back as a variable length array
    // cSpell: ignore zeroarray
    public static class RobDefZeroLengthArrayTest
    {
        public static void RunTestZeroLengthArrayToString()
        {
            var def = new ServiceDefinition();
            def.FromString("service example.zeroarray\n\nstdver 0.10\n\nstruct S\nfield double[0] a\nfield double[] b\nfield double[3-] c\nfield double[2] d\nend\n");
            var text = def.ToString();
            var def2 = new ServiceDefinition();
            def2.FromString(text);
            foreach (var n in new[] { "a", "b", "c", "d" })
            {
                var t1 = ((PropertyDefinition)def.Structures["S"].Members[n]).Type;
                var t2 = ((PropertyDefinition)def2.Structures["S"].Members[n]).Type;
                if (t1.ArrayVarLength != t2.ArrayVarLength || !t1.ArrayLength.SequenceEqual(t2.ArrayLength))
                {
                    Console.WriteLine("Field {0} changed: {1} -> {2}", n, t1.ToString(), t2.ToString());
                }
                RRAssert.AreEqual(t1.ArrayVarLength, t2.ArrayVarLength);
                RRAssert.IsTrue(t1.ArrayLength.SequenceEqual(t2.ArrayLength));
            }
            RRAssert.IsTrue(((PropertyDefinition)def.Structures["S"].Members["a"]).Type.ToString().StartsWith("double[0] "));
            RRAssert.IsTrue(((PropertyDefinition)def.Structures["S"].Members["b"]).Type.ToString().StartsWith("double[] "));
            Console.WriteLine("RobDefZeroLengthArrayTest.RunTestZeroLengthArrayToString passed");
        }
    }
}
