using System.IO;
using UnityEditor;
using UnityEngine;

namespace NthLife.UI.Editor
{
    /// <summary>
    /// 도트 캐릭터를 한 장에 모아 PNG로 내보내요 (결정 305). 모양을 눈으로 확인할 때 써요.
    /// 메뉴: NthLife/도트 캐릭터 미리보기 내보내기. 결과는 Temp/pixel_preview.png예요 (저장소에 안 들어가요).
    /// </summary>
    public static class PixelPreview
    {
        private const int Zoom = 8;

        [MenuItem("NthLife/도트 캐릭터 미리보기 내보내기")]
        public static void Export()
        {
            PixelLook look = Sample();
            var poses = new[]
            {
                new CharacterPose { Yaw = CharacterPose.StandYaw, Eyes = 1f },
                new CharacterPose { Yaw = 45f, Eyes = 1f },
                new CharacterPose { Yaw = -135f, Eyes = 1f },
                new CharacterPose { Yaw = -45f, Eyes = 0.1f },
            };
            var sheet = new PixelCanvas(PixelFigure.Width * poses.Length, PixelFigure.Height);
            for (int i = 0; i < poses.Length; i++)
            {
                var pose = new PixelPose(poses[i]);
                PixelCanvas one = PixelFigure.Draw(look, pose);
                one = pose.Left ? one.Mirrored() : one;
                Paste(sheet, one, i * PixelFigure.Width);
            }

            Texture2D tex = sheet.ToTexture("sheet");
            File.WriteAllBytes("Temp/pixel_preview.png", Enlarge(tex, Zoom).EncodeToPNG());
            Debug.Log("도트 미리보기: " + Path.GetFullPath("Temp/pixel_preview.png"));
        }

        [MenuItem("NthLife/도트 장면 미리보기 내보내기")]
        public static void ExportScenes()
        {
            string[] names = { "street", "home", "school", "playground", "academy", "amusement", "arcade", "cinema", "cafe" };
            var sheet = new Texture2D(PixelScenes.Size * 3, PixelScenes.Size * 3, TextureFormat.RGBA32, false);
            for (int i = 0; i < names.Length; i++)
            {
                Texture2D tex = PixelScenes.Find(names[i]).back.texture;
                int x = i % 3 * PixelScenes.Size;
                int y = (2 - i / 3) * PixelScenes.Size;
                sheet.SetPixels(x, y, PixelScenes.Size, PixelScenes.Size, tex.GetPixels());
            }

            File.WriteAllBytes("Temp/pixel_scenes.png", Enlarge(sheet, 3).EncodeToPNG());
            Debug.Log("도트 장면 미리보기: " + Path.GetFullPath("Temp/pixel_scenes.png"));
        }

        private static PixelLook Sample()
        {
            var look = new PixelLook
            {
                Skin = new Color32(0xF1, 0xCB, 0xAF, 255),
                Hair = new Color32(0x4A, 0x30, 0x28, 255),
                HairStyle = "hair_side",
                Leg = "leg_pants",
                LegColor = new Color32(0x3C, 0x4A, 0x6B, 255),
                Shoe = "shoe_sneaker",
                ShoeColor = new Color32(0x8C, 0x5A, 0x3C, 255),
                Sleeve = "sleeve_long",
                SleeveColor = new Color32(0xD9, 0x7B, 0x5A, 255),
                Top = "top_shirt",
                TopColor = new Color32(0xD9, 0x7B, 0x5A, 255),
                Brow = new Color32(0x2B, 0x1F, 0x1D, 255),
            };
            look.Props["backpack"] = new Color32(0x2F, 0x7F, 0x86, 255);
            look.Props["backpack_straps"] = new Color32(0x24, 0x5E, 0x64, 255);
            return look;
        }

        private static void Paste(PixelCanvas to, PixelCanvas from, int x0)
        {
            for (int y = 0; y < from.Height; y++)
            {
                for (int x = 0; x < from.Width; x++)
                {
                    to.Set(x0 + x, y, from.Get(x, y));
                }
            }
        }

        private static Texture2D Enlarge(Texture2D tex, int zoom)
        {
            var big = new Texture2D(tex.width * zoom, tex.height * zoom);
            var back = new Color(0.9f, 0.88f, 0.82f, 1f);
            for (int y = 0; y < big.height; y++)
            {
                for (int x = 0; x < big.width; x++)
                {
                    Color p = tex.GetPixel(x / zoom, y / zoom);
                    big.SetPixel(x, y, p.a > 0.5f ? p : back);
                }
            }

            return big;
        }
    }
}
