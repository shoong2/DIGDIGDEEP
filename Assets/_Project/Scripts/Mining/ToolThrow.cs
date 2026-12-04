using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 다이너마이트 던지기 연출. 휘두르는 클립의 releaseTime에 손의 도구를 숨기고, 똑같이 생긴 막대를
    /// 포물선으로 날려 발 앞 블록 위에 떨어뜨린다. 떨어지는 순간 = 실제 타격(폭발) 순간이 되도록
    /// MinerRig.impactTime = releaseTime + flightTime 으로 맞춰 둔다 (MinerPrefabBuilder가 넣는다).
    /// 화면 연출만 하고 게임 판정은 건드리지 않는다.
    /// </summary>
    [DefaultExecutionOrder(110)]   // MinerRig(100)가 도구 자세를 놓은 뒤에 읽는다
    public class ToolThrow : MonoBehaviour
    {
        [Tooltip("공격 클립에서 손을 떠나는 순간(초, 클립 시간)")]
        public float releaseTime = 0.2f;
        [Tooltip("날아가는 시간(초, 클립 시간). 손을 떠나 이만큼 뒤에 터진다")]
        public float flightTime = 0.3f;
        [Tooltip("포물선 꼭대기 높이(칸)")]
        public float arcHeight = 0.6f;
        [Tooltip("발 앞 몇 칸 지점에 떨어지는지 (바라보는 쪽 +)")]
        public float landForward = 0.42f;
        [Tooltip("떨어지는 높이 (발 기준, 칸)")]
        public float landHeight = 0.1f;
        [Tooltip("날아가는 동안 도는 각도(도)")]
        public float spin = 540f;

        MinerRig _rig;
        SpriteRenderer _handle, _head;
        Transform _flyer;
        SpriteRenderer _flyHandle, _flyHead;
        Vector3 _from, _to, _centerLocal;
        Quaternion _fromRot;
        float _dir;
        bool _inFlight;

        void Awake()
        {
            _rig = GetComponent<MinerRig>();
            _head = _rig.toolHead;
            _handle = _head != null ? _head.transform.parent.GetComponent<SpriteRenderer>() : null;
        }

        void OnDisable() => EndFlight();
        void OnDestroy() { if (_flyer != null) Destroy(_flyer.gameObject); }

        void LateUpdate()
        {
            if (_handle == null) return;
            float t = _rig.attackTime;
            float land = releaseTime + flightTime;
            // 플레이 중 값을 고쳐도 터지는 순간이 떨어지는 순간과 맞게 (MinerView가 다음 프레임에 읽는다)
            _rig.impactTime = land;
            _rig.attackLength = Mathf.Max(_rig.attackLength, land + 0.1f);

            // 손을 떠난 뒤 공격이 끝날 때까지 손은 비어 있다. 다음 공격이 시작되면 새 막대를 쥔다
            bool thrown = t >= releaseTime;
            _handle.enabled = !thrown;
            _head.enabled = !thrown;

            if (thrown && t < land)
            {
                if (!_inFlight) Launch();
                Fly((t - releaseTime) / Mathf.Max(0.01f, flightTime));
            }
            else EndFlight();
        }

        void Launch()
        {
            if (_flyer == null) BuildFlyer();
            _inFlight = true;
            _dir = -Mathf.Sign(transform.lossyScale.x);   // SPUM: +x 크기 = 왼쪽(-x)을 봄
            _centerLocal = _handle.sprite.bounds.center;   // 막대 가운데를 축으로 돈다
            _from = _handle.transform.TransformPoint(_centerLocal);
            _to = transform.position + new Vector3(_dir * landForward, landHeight, 0f);

            // 좌우가 뒤집힌 광부 안의 각도는 rotation만으로 옮길 수 없다: 실제 위·오른쪽 축에서 각도와 뒤집힘을 읽는다
            Vector3 up = _handle.transform.TransformVector(Vector3.up);
            Vector3 right = _handle.transform.TransformVector(Vector3.right);
            float mirror = Vector3.Cross(right, up).z >= 0f ? 1f : -1f;
            _fromRot = Quaternion.Euler(0f, 0f, Mathf.Atan2(-up.x, up.y) * Mathf.Rad2Deg);
            _flyer.localScale = new Vector3(right.magnitude * mirror, up.magnitude, 1f);
            _flyHandle.transform.localPosition = -_centerLocal;
            _flyHandle.sprite = _handle.sprite;
            _flyHead.sprite = _head.sprite;
            _flyHead.color = _head.color;   // 등급 색
            _flyer.gameObject.SetActive(true);
        }

        void Fly(float u)
        {
            u = Mathf.Clamp01(u);
            Vector3 p = Vector3.Lerp(_from, _to, u) + Vector3.up * (arcHeight * 4f * u * (1f - u));
            // 앞으로 굴러가게: 오른쪽으로 던지면 시계 방향
            _flyer.SetPositionAndRotation(p, _fromRot * Quaternion.Euler(0f, 0f, -_dir * spin * u));
        }

        void EndFlight()
        {
            _inFlight = false;
            if (_flyer != null) _flyer.gameObject.SetActive(false);
        }

        /// 손의 막대와 똑같이 생긴 날아가는 막대. 광부 밖(월드)에 두어 광부가 움직여도 궤적이 흔들리지 않는다
        void BuildFlyer()
        {
            _flyer = new GameObject(name + "_Thrown").transform;
            var handleGo = new GameObject("Handle");
            handleGo.transform.SetParent(_flyer, false);
            _flyHandle = handleGo.AddComponent<SpriteRenderer>();
            var headGo = new GameObject("Head");
            headGo.transform.SetParent(handleGo.transform, false);
            _flyHead = headGo.AddComponent<SpriteRenderer>();
            _flyHandle.sharedMaterial = _flyHead.sharedMaterial = _handle.sharedMaterial;
            // 광부(SortingGroup 10)보다 앞, 타격 숫자(20)보다 뒤
            _flyHandle.sortingOrder = 12;
            _flyHead.sortingOrder = 13;
            _flyer.gameObject.SetActive(false);
        }
    }
}
