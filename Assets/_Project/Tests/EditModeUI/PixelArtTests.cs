using System.Linq;
using NthLife.Life;
using NUnit.Framework;
using UnityEngine;

namespace NthLife.UI.Tests
{
    /// <summary>
    /// 도트 그리기(결정 305): 캔버스 도형·외곽선, 자세 줄이기, 캐릭터 그림, 쿼터뷰 투영, 장면, 상자 그림.
    /// </summary>
    public sealed class PixelArtTests
    {
        private static readonly Color32 s_red = new Color32(255, 0, 0, 255);

        private static PixelLook Look()
        {
            var look = new PixelLook { Top = "top_tee", TopColor = s_red, Leg = "leg_pants", Shoe = "shoe_sneaker" };
            look.LegColor = new Color32(0, 0, 255, 255);
            look.ShoeColor = new Color32(80, 60, 40, 255);
            look.HairStyle = "hair_short";
            return look;
        }

        private static int Opaque(PixelCanvas canvas)
        {
            int count = 0;
            for (int y = 0; y < canvas.Height; y++)
            {
                for (int x = 0; x < canvas.Width; x++)
                {
                    count += canvas.Get(x, y).a == 255 ? 1 : 0;
                }
            }

            return count;
        }

        [Test]
        public void ShapesFillWholePixelsWithoutBlending()
        {
            var canvas = new PixelCanvas(8, 8);
            canvas.Rect(1, 1, 3, 2, s_red);
            Assert.That(Opaque(canvas), Is.EqualTo(6));
            canvas.Ellipse(5f, 5f, 2f, 2f, s_red);
            Assert.That(canvas.Get(5, 5).a, Is.EqualTo(255));
            Assert.That(canvas.Get(0, 7).a, Is.EqualTo(0));
        }

        [Test]
        public void OutlineWrapsTheShapeWithOneDarkerPixel()
        {
            var canvas = new PixelCanvas(6, 6);
            canvas.Rect(2, 2, 2, 2, s_red);
            canvas.Outline(0.5f);
            Assert.That(Opaque(canvas), Is.EqualTo(4 + 8), "윗·아래·양옆 한 점씩, 대각선 모서리는 없어요");
            Assert.That(canvas.Get(2, 1).r, Is.EqualTo(128).Within(1));
        }

        [Test]
        public void MirroredFlipsLeftAndRightAndTextureIsPointFiltered()
        {
            var canvas = new PixelCanvas(4, 2);
            canvas.Set(0, 0, s_red);
            Assert.That(canvas.Mirrored().Get(3, 0).r, Is.EqualTo(255));
            Texture2D texture = canvas.ToTexture("t");
            Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(texture.GetPixel(0, 1).r, Is.EqualTo(1f), "위가 0인 캔버스를 유니티 좌표(아래가 0)로 뒤집어요");
            Object.DestroyImmediate(texture);
        }

        [Test]
        public void PolygonFillsADiamond()
        {
            var canvas = new PixelCanvas(16, 8);
            canvas.Poly(new[] { new Vector2(8, 0), new Vector2(16, 4), new Vector2(8, 8), new Vector2(0, 4) }, s_red);
            Assert.That(canvas.Get(8, 4).a, Is.EqualTo(255));
            Assert.That(canvas.Get(0, 0).a, Is.EqualTo(0));
            Assert.That(Opaque(canvas), Is.InRange(60, 68), "마름모 넓이는 가로×세로의 절반(64)쯤이에요");
        }

        [TestCase(18f, false, false)]
        [TestCase(45f, false, false)]
        [TestCase(-45f, false, true)]
        [TestCase(-135f, true, true)]
        [TestCase(135f, true, false)]
        public void FourFacingsComeFromYaw(float yaw, bool back, bool left)
        {
            var pose = new PixelPose(new CharacterPose { Yaw = yaw, Eyes = 1f });
            Assert.That(pose.Back, Is.EqualTo(back));
            Assert.That(pose.Left, Is.EqualTo(left));
        }

        [Test]
        public void WalkingHasThreeFootStepsAndStandingHasNone()
        {
            float cycle = 1f / CharacterPose.WalkCycles;
            Assert.That(new PixelPose(CharacterPose.For("walk", cycle * 0.25f)).Step, Is.EqualTo(1));
            Assert.That(new PixelPose(CharacterPose.For("walk", cycle * 0.75f)).Step, Is.EqualTo(2));
            Assert.That(new PixelPose(CharacterPose.For("walk", 0f)).Step, Is.EqualTo(0));
            Assert.That(new PixelPose(CharacterPose.For("idle", 0.5f)).Step, Is.EqualTo(0));
        }

        [Test]
        public void ActionAndBlinkChangeThePoseKeySoThePictureIsRedrawn()
        {
            string idle = new PixelPose(CharacterPose.For("idle", 1f)).Key;
            Assert.That(new PixelPose(CharacterPose.For("write", 1f)).Key, Is.Not.EqualTo(idle));
            Assert.That(new PixelPose(CharacterPose.For("idle", 0.07f)).Key, Is.Not.EqualTo(idle));
            Assert.That(new PixelPose(CharacterPose.For("idle", 1f)).Key, Is.EqualTo(idle));
        }

        [Test]
        public void FigureFitsTheCanvasAndLeavesItsCornersEmpty()
        {
            PixelCanvas figure = PixelFigure.Draw(Look(), new PixelPose(new CharacterPose { Eyes = 1f }));
            Assert.That(figure.Width, Is.EqualTo(PixelFigure.Width));
            Assert.That(figure.Height, Is.EqualTo(PixelFigure.Height));
            Assert.That(Opaque(figure), Is.GreaterThan(300));
            Assert.That(figure.Get(0, 0).a, Is.EqualTo(0), "캔버스 모서리는 비어 있어요");
        }

        [Test]
        public void FrontAndBackAreDifferentPicturesAndTheSameInputGivesTheSamePicture()
        {
            PixelLook look = Look();
            var frontPose = new PixelPose(new CharacterPose { Yaw = 18f, Eyes = 1f });
            var backPose = new PixelPose(new CharacterPose { Yaw = -135f, Eyes = 1f });
            PixelCanvas front = PixelFigure.Draw(look, frontPose);
            PixelCanvas back = PixelFigure.Draw(look, backPose);
            PixelCanvas again = PixelFigure.Draw(look, frontPose);
            int differing = 0;
            int different = 0;
            for (int y = 0; y < front.Height; y++)
            {
                for (int x = 0; x < front.Width; x++)
                {
                    differing += front.Get(x, y).Equals(again.Get(x, y)) ? 0 : 1;
                    different += front.Get(x, y).Equals(back.Get(x, y)) ? 0 : 1;
                }
            }

            Assert.That(differing, Is.EqualTo(0));
            Assert.That(different, Is.GreaterThan(30));
        }

        [Test]
        public void HeadTopIsLowerForChildrenWhoseBodiesAreShorter()
        {
            PixelLook child = Look();
            child.Scale = new Vector3(0.6f, 0.7f, 1.12f);
            PixelLook adult = Look();
            Assert.That(PixelFigure.TopFraction(child), Is.LessThan(PixelFigure.TopFraction(adult)));
            Assert.That(PixelFigure.TopFraction(adult), Is.InRange(0.7f, 0.99f));
        }

        [Test]
        public void IsometricProjectionIsTwoToOne()
        {
            var origin = new Vector2(80f, 40f);
            Assert.That(PixelIso.P(origin, 1f, 0f), Is.EqualTo(new Vector2(88f, 44f)));
            Assert.That(PixelIso.P(origin, 0f, 1f), Is.EqualTo(new Vector2(72f, 44f)));
            Assert.That(PixelIso.P(origin, 1f, 1f, 10f), Is.EqualTo(new Vector2(80f, 38f)));
        }

        [Test]
        public void StreetStopsAreEvenlySpacedAlongTheRoad()
        {
            for (int i = 1; i < 5; i++)
            {
                Vector2 step = PixelScenes.StreetStand(i) - PixelScenes.StreetStand(i - 1);
                Assert.That(step.x, Is.GreaterThan(0.1f));
                Assert.That(step.y, Is.EqualTo(-step.x * 0.5f).Within(0.001f), "길은 가로 2에 세로 1로 내려가요");
            }
        }

        // [회사] 버튼 그림에서 높은 건물의 지붕이 잘리지 않아요 (게시판 8).
        [Test]
        public void OfficeIconShowsTheWholeRoof()
        {
            Sprite icon = PixelScenes.StopIcon(1, "street_work");
            Rect r = icon.rect;
            Color32 roof = PixelCanvas.Rgb(0x8EA0BC);
            Color[] top = icon.texture.GetPixels((int)r.x, (int)r.yMax - 1, (int)r.width, 1);
            Color[] all = icon.texture.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height);
            Assert.That(System.Array.Exists(all, p => ((Color32)p).Equals(roof)), Is.True, "지붕이 보여요");
            Assert.That(System.Array.Exists(top, p => ((Color32)p).Equals(roof)), Is.False, "지붕이 윗변에 닿지 않아요");
        }

        [Test]
        public void EveryRoomHasASpotInsideAndPeopleOnTheFloor()
        {
            foreach (string name in System.Array.FindAll(PixelScenes.Names, room => !room.StartsWith("street")))
            {
                PixelScenes.Scene scene = PixelScenes.Find(name);
                Assert.That(scene.spot.x, Is.InRange(0.1f, 0.9f), name);
                Assert.That(scene.spot.y, Is.InRange(0.1f, 0.6f), name);
                Assert.That(scene.people.Length, Is.InRange(PixelScenes.IsHome(name) ? 0 : 1, 5), name);
            }

            Assert.That(PixelScenes.Find("nowhere"), Is.Null);
            Assert.That(PixelScenes.Find("home"), Is.SameAs(PixelScenes.Find("home")), "한 번 그린 장면을 다시 써요");
        }

        // 사람 폭이 17~20점이라 18점보다 가까우면 서로 가려요 (게시판 28).
        [Test]
        public void PeopleStandApartInEveryRoom()
        {
            foreach (string name in PixelScenes.Names)
            {
                PixelScenes.Scene scene = PixelScenes.Find(name);
                for (int i = 0; !name.StartsWith("street") && i < scene.people.Length; i++)
                {
                    float x = scene.people[i].spot.x;
                    Assert.That(Gap(x, scene.spot.x), Is.GreaterThanOrEqualTo(18f), $"{name}: 나와 {i}번 사람");
                    for (int j = 0; j < i; j++)
                    {
                        Assert.That(Gap(x, scene.people[j].spot.x), Is.GreaterThanOrEqualTo(18f), $"{name}: {j}와 {i}");
                    }
                }
            }
        }

        private static readonly string[] s_deskRooms =
        {
            "school", "company", "company_ceo", "lab", "gov_office", "academy_class", "library", "dorm",
        };

        // 집의 가족 자리도 나와 가족끼리 18점 넘게 떨어져요 (게시판 69).
        [Test]
        public void FamilyStandsApartAtHome()
        {
            foreach (string name in PixelScenes.Names)
            {
                if (!PixelScenes.IsHome(name))
                {
                    continue;
                }

                Vector2 me = PixelScenes.Find(name).spot;
                Vector2[] spots = PixelScenes.FamilySpots(name);
                Assert.That(spots.Length, Is.EqualTo(4), name);
                for (int i = 0; i < spots.Length; i++)
                {
                    Assert.That(Gap(spots[i].x, me.x), Is.GreaterThanOrEqualTo(18f), $"{name}: 나와 {i}번");
                    for (int j = 0; j < i; j++)
                    {
                        Assert.That(Gap(spots[i].x, spots[j].x), Is.GreaterThanOrEqualTo(18f), $"{name}: {j}와 {i}");
                    }
                }
            }
        }

        // 책상이 있는 방은 책상 뒤에 앉는 자리가 있고 책상 앞면이 다리를 덮어요 (게시판 3).
        [Test]
        public void DeskRoomsHaveASeatBehindTheDesk()
        {
            foreach (string name in PixelScenes.Names)
            {
                bool desk = PixelScenes.IsHome(name) || System.Array.IndexOf(s_deskRooms, name) >= 0;
                PixelScenes.Scene scene = PixelScenes.Find(name);
                Assert.That(scene.seat.HasValue, Is.EqualTo(desk), name);
                if (!desk)
                {
                    continue;
                }

                Vector2 legs = scene.seat.Value * PixelScenes.Size;
                PixelScenes.Desk mine = System.Array.Find(scene.desks, at => at.seat == scene.seat.Value);
                Color covered = mine.front.texture.GetPixel((int)legs.x, (int)legs.y + 3);
                Assert.That(covered.a, Is.GreaterThan(0f), name + " 다리를 덮어요");
                foreach (PixelScenes.Person person in scene.people)
                {
                    Assert.That(Gap(person.spot.x, scene.seat.Value.x), Is.GreaterThanOrEqualTo(18f), name);
                }
            }
        }

        // 책상 위의 서류는 업무함이 쌓일수록 높아져요 (게시판 3-2-2).
        [TestCase(1, 5)]
        [TestCase(2, 5)]
        [TestCase(4, 5)]
        [TestCase(5, 5)]
        public void PapersGrowWithTheInbox(int level, int top)
        {
            int Painted(int count) => PixelScenes.Papers(level, top, count).texture.GetPixels32().Count(p => p.a > 0);
            Assert.That(Painted(1), Is.GreaterThan(0));
            Assert.That(Painted(PixelScenes.MaxPapers), Is.GreaterThan(Painted(1)));
        }

        // 사무실의 직급별 자리와 후배 자리마다 책상이 있고, 함께 앉는 사람끼리 겹치지 않아요 (게시판 3-2-1).
        [Test]
        public void OfficeSeatsHaveDesksAndStandApart()
        {
            PixelScenes.Desk[] desks = PixelScenes.Find("company").desks;
            for (int level = 1; level <= WorkRules.ManagementTopLevel; level++)
            {
                const int last = WorkRules.ManagementTopLevel;
                bool top = level == last;
                var seats = new System.Collections.Generic.List<Vector2> { TeamPresenter.OfficeSeat(level, last) };
                var team = new[] { new TeamMember(0), new TeamMember(1), new TeamMember(2) };
                seats.AddRange(System.Array.ConvertAll(TeamPresenter.Office(level, last, team), p => p.spot));
                for (int i = 0; i < seats.Count; i++)
                {
                    bool atDesk = System.Array.Exists(desks, desk => desk.seat == seats[i]);
                    Assert.That(top || atDesk, Is.True, $"직급 {level}: {i}번 자리에 책상");
                    for (int j = 0; j < i; j++)
                    {
                        Assert.That(Gap(seats[i].x, seats[j].x), Is.GreaterThanOrEqualTo(18f), $"직급 {level}: {j}와 {i}");
                    }
                }
            }
        }

        // 네 집은 서로 다른 그림이고, 이사한 날의 그림도 달라요. 모르는 사람은 없고 본가에만 부모님이 있어요 (게시판 56).
        [Test]
        public void EveryHomeIsItsOwnRoomAndOnlyParentsLiveInTheFirst()
        {
            var seen = new System.Collections.Generic.HashSet<Sprite>();
            foreach (HomeStage home in System.Enum.GetValues(typeof(HomeStage)))
            {
                foreach (bool boxes in new[] { false, true })
                {
                    PixelScenes.Scene scene = PixelScenes.Find(PixelScenes.HomeName(home, boxes));
                    Assert.That(scene, Is.Not.Null, home.ToString());
                    seen.Add(scene.back);
                    string[] people = System.Array.ConvertAll(scene.people, person => person.who);
                    Assert.That(people, Is.EqualTo(home == HomeStage.Parents
                        ? new[] { "female_parent", "male_parent" } : new string[0]));
                }
            }

            Assert.That(seen.Count, Is.EqualTo(8), "오피스텔과 전세는 같은 방이에요");
        }

        // 거리에 서 있는 사람은 내가 걷는 줄에서 사람 키(44점)보다 멀어요. 걷는 사람은 스쳐 지나가요.
        [Test]
        public void NobodyStandsInTheWayOnTheStreet()
        {
            foreach (PixelScenes.Person person in PixelScenes.Find("street").people)
            {
                if (person.speed == 0f)
                {
                    float gap = PixelScenes.RoadY(person.spot.x) - person.spot.y;
                    Assert.That(gap * PixelScenes.Size, Is.GreaterThanOrEqualTo(44f));
                }
            }
        }

        private static float Gap(float a, float b) => Mathf.Round(Mathf.Abs(a - b) * PixelScenes.Size);

        // 창밖 하늘만 시간대 색으로 바뀌고 나머지 점은 그대로예요 (달력 개편 1-4). 회사는 창밖 하늘(0xA9D4F5)이에요.
        [TestCase("home", 0xBFE3F0)]
        [TestCase("company", 0xA9D4F5)]
        public void WindowSkyChanges(string name, int daySky)
        {
            Color32[] day = PixelScenes.Find(name).back.texture.GetPixels32();
            Color32[] night = PixelScenes.Find(name, SkyPhase.Night).back.texture.GetPixels32();
            Color32 dayColor = PixelCanvas.Rgb(daySky);
            Color32 nightColor = PixelCanvas.Rgb(0x2B3566);
            int changed = 0;
            for (int i = 0; i < day.Length; i++)
            {
                if (day[i].Equals(night[i]))
                {
                    continue;
                }

                changed++;
                Assert.That(day[i], Is.EqualTo(dayColor), "창 밖의 점은 그대로예요");
                Assert.That(night[i], Is.EqualTo(nightColor));
            }

            Assert.That(changed, Is.GreaterThan(50), "창 점이 바뀌어요");
            Assert.That(PixelScenes.Find(name, SkyPhase.Night), Is.SameAs(PixelScenes.Find(name, SkyPhase.Night)));
        }

        // 거리(하늘 없음)와 창이 없는 장면은 시간대마다 같은 그림이라 따로 만들지 않아요. 놀이공원 회전목마 의자는
        // 창과 같은 색이어도 바뀌지 않아요.
        [TestCase("street")]
        [TestCase("amusement")]
        [TestCase("arcade")]
        public void StreetHasNoSkyVariant(string name)
        {
            PixelScenes.Scene day = PixelScenes.Find(name);
            foreach (SkyPhase phase in new[] { SkyPhase.Evening, SkyPhase.Night, SkyPhase.Dawn })
            {
                Assert.That(PixelScenes.Find(name, phase), Is.SameAs(day), phase.ToString());
            }

            Assert.That(PixelScenes.Find(name, SkyPhase.Day), Is.SameAs(day));
        }

        [Test]
        public void PanelSpriteHasNotchedCornersAndNineSliceBorder()
        {
            Sprite sprite = PixelPanel.Get();
            Assert.That(sprite.border, Is.EqualTo(new Vector4(3f, 3f, 3f, 3f)));
            Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(sprite.texture.GetPixel(0, 0).a, Is.EqualTo(0f));
            Assert.That(sprite.texture.GetPixel(4, 4).a, Is.EqualTo(1f));
        }
    }
}
