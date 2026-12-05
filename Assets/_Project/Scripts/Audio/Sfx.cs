using System;

namespace DigDeep
{
    /// <summary>
    /// 게임에서 쓰는 효과음 종류. 소리 파일은 <see cref="SoundLibrary"/>에 꽂는다.
    /// 파일 이름 규칙: sfx_&lt;이름을 snake_case로&gt;[_2, _3 ...] (예: sfx_bedrock_hit.wav, sfx_hit_2.wav).
    /// 값이 에셋에 숫자로 저장되므로 새 소리는 맨 뒤에만 추가한다. 이름은 파일 이름과 묶여 있다.
    /// </summary>
    public enum Sfx
    {
        Hit,
        BedrockHit,
        Break,
        Ore,
        Gem,
        Blast,
        BedrockAppear,
        BedrockBreak,
        Upgrade,
        Gacha,
        Merge,
        Rebirth,
        Click,
        /// 드릴이 파는 동안 반복 (한 번씩 치는 소리가 아니라 이어지는 소리)
        Drill,
        /// 곡괭이가 블록에 닿는 순간
        Pickaxe,
        /// 삽이 흙에 박히는 순간
        Shovel,
    }

    /// <summary>
    /// 게임 로직(GameSession)에 이벤트가 없는 화면 조작(강화 구매·뽑기·합성)을 알리는 통로.
    /// 화면 코드는 성공했을 때 <see cref="Play"/>만 부르고, 소리 쪽(<see cref="SoundManager"/>)이 구독한다.
    /// 구독자가 없으면 아무 일도 일어나지 않는다.
    /// </summary>
    public static class UiSound
    {
        public static event Action<Sfx> Requested;

        public static void Play(Sfx sfx) => Requested?.Invoke(sfx);
    }
}
