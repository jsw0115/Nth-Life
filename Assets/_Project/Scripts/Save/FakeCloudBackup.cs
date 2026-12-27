#if UNITY_EDITOR
using System;
using System.Collections.Generic;

namespace NthLife.Save
{
    /// <summary>
    /// 에디터와 시험에서만 쓰는 가짜 백업 서버예요. 메모리에만 두고, 파일 전체가 에디터 전용이라 출시 빌드에는 이 클래스가
    /// 없어요.
    /// </summary>
    public sealed class FakeCloudBackup : ICloudBackup
    {
        private readonly Queue<Action> _waiting = new Queue<Action>();

        /// <summary>서버에 있는 백업. 없으면 null이에요.</summary>
        public CloudCopy Copy { get; set; }

        /// <summary>true면 올리기와 받기가 모두 실패해요.</summary>
        public bool Fails { get; set; }

        /// <summary>true면 올리기만 실패해요.</summary>
        public bool UploadFails { get; set; }

        /// <summary>true면 받기 결과를 <see cref="Arrive"/>를 부를 때 줘요.</summary>
        public bool Delayed { get; set; }

        /// <summary>올릴 때 적는 서버 시간 (UTC 밀리초).</summary>
        public long Now { get; set; }

        /// <inheritdoc />
        public void Upload(string json, string checksum, Action<bool> done)
        {
            bool ok = !Fails && !UploadFails;
            if (ok)
            {
                Copy = new CloudCopy(json, checksum, Now);
            }

            done(ok);
        }

        /// <inheritdoc />
        public void Download(Action<bool, CloudCopy> done)
        {
            // 서버는 요청을 받은 때의 백업을 답해요. 답이 오기 전에 바뀐 것은 담기지 않아요.
            bool ok = !Fails;
            CloudCopy copy = ok ? Copy : null;
            Action answer = () => done(ok, copy);
            if (Delayed)
            {
                _waiting.Enqueue(answer);
                return;
            }

            answer();
        }

        /// <summary>미뤄 둔 받기 결과를 먼저 요청한 것부터 하나 줘요.</summary>
        public void Arrive() => _waiting.Dequeue()();
    }
}
#endif
