using UnityEngine;

namespace ZeroPoint.ThirdPerson
{
    public static class MannyRig
    {
        public static string Bone(string role) => role switch
        {
            "root" => "bone_edf4a1b41927bcee",
            "pelvis" => "bone_598a80e1227269b3",
            "spine_01" => "bone_52d9388914b963c6",
            "spine_03" => "bone_6ab5603b26fbb813",
            "spine_05" => "bone_e3d2e4ec60ee14f7",
            "neck_01" => "bone_5d888dab06e82f65",
            "head" => "bone_c62622da9607f4d0",
            "clavicle_l" => "bone_9ad3e8df222492cd",
            "upperarm_l" => "bone_ffc060b3d3bb994c",
            "lowerarm_l" => "bone_adc75f8b34c0b431",
            "hand_l" => "bone_db685619bd1fdaed",
            "thigh_l" => "bone_e6eafbdde8b36d4f",
            "calf_l" => "bone_1aba5350160712f1",
            "foot_l" => "bone_1aa200d5d0fcab0d",
            "ball_l" => "bone_431095e51c0b013b",
            "thumb_01_l" => "bone_557540e6b74531b4",
            "thumb_02_l" => "bone_557543e6b74536cd",
            "thumb_03_l" => "bone_557542e6b745351a",
            "index_01_l" => "bone_81c6f5884ad4de20",
            "index_02_l" => "bone_81c6f8884ad4e339",
            "index_03_l" => "bone_81c6f7884ad4e186",
            "middle_01_l" => "bone_725b9714677d354e",
            "middle_02_l" => "bone_725b9614677d339b",
            "middle_03_l" => "bone_725b9514677d31e8",
            "ring_01_l" => "bone_17f12e2e41d683a6",
            "ring_02_l" => "bone_17f12d2e41d681f3",
            "ring_03_l" => "bone_17f12c2e41d68040",
            "pinky_01_l" => "bone_4526c1c0f486e19d",
            "pinky_02_l" => "bone_4526bec0f486dc84",
            "pinky_03_l" => "bone_4526bfc0f486de37",
            "clavicle_r" => "bone_9a6db8df21cd8e0b",
            "upperarm_r" => "bone_ff7590b3d37bff62",
            "lowerarm_r" => "bone_ad7d578b34826e1f",
            "hand_r" => "bone_db022619bcc8d62b",
            "thigh_r" => "bone_e6e3e3dde8ad25d9",
            "calf_r" => "bone_1a6f4b5015c719df",
            "foot_r" => "bone_1a3bd0d5d0a5a64b",
            "ball_r" => "bone_42ee95e51bee1ad5",
            "thumb_01_r" => "bone_71d9a57cb2ed016e",
            "thumb_02_r" => "bone_71d9a47cb2ecffbb",
            "thumb_03_r" => "bone_71d9a37cb2ecfe08",
            "index_01_r" => "bone_8f68f25eac249f9a",
            "index_02_r" => "bone_8f68f15eac249de7",
            "index_03_r" => "bone_8f68f05eac249c34",
            "middle_01_r" => "bone_bd207b43e7108354",
            "middle_02_r" => "bone_bd207e43e710886d",
            "middle_03_r" => "bone_bd207d43e71086ba",
            "ring_01_r" => "bone_3efac1db1daa8c8c",
            "ring_02_r" => "bone_3efac4db1daa91a5",
            "ring_03_r" => "bone_3efac3db1daa8ff2",
            "pinky_01_r" => "bone_f4370e5590ebe08f",
            "pinky_02_r" => "bone_f4370f5590ebe242",
            "pinky_03_r" => "bone_f437105590ebe3f5",
            "index_metacarpal_l" => "bone_6b0862c7234f1c7d",
            "middle_metacarpal_l" => "bone_395c71f93fb4247f",
            "ring_metacarpal_l" => "bone_10884e4f124801a1",
            "pinky_metacarpal_l" => "bone_c6175b0cc18dbea4",
            "index_metacarpal_r" => "bone_c02daf60a4cf9d6f",
            "middle_metacarpal_r" => "bone_8b86e521f288aa95",
            "ring_metacarpal_r" => "bone_ad14f19b43b86703",
            "pinky_metacarpal_r" => "bone_8f427e958337ddbe",
            _ => throw new System.ArgumentException(role)
        };

        public static System.Collections.Generic.IEnumerable<Transform> FingerJoints(Transform root, string side)
        {
            foreach (string name in new[] { "thumb", "index", "middle", "ring", "pinky" })
                for (int j = 1; j <= 3; j++)
                    yield return Find(root, name + "_0" + j + "_" + side);
        }

        public static Transform Find(Transform root, string role)
        {
            string id = Bone(role);
            foreach (var bone in root.GetComponentsInChildren<Transform>(true))
                if (bone.name == id) return bone;
            return null;
        }
    }
}
