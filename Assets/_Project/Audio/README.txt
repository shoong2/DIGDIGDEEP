이 폴더에 소리 파일을 넣고 Unity 메뉴 DigDeep > 소리 파일 연결 을 누르면
SoundLibrary(Assets/_Project/ScriptableObjects/SoundLibrary.asset)에 자동으로 꽂힙니다.
(씬을 다시 빌드해도 자동 연결됩니다.) 파일이 없는 소리는 조용히 건너뜁니다.

확장자는 wav / ogg / mp3 아무거나. 하위 폴더도 찾습니다.
같은 소리를 여러 개 넣으면(_2, _3 ...) 재생할 때마다 무작위로 하나를 고릅니다.

sfx_hit              블록 타격 (아주 자주 남)        예: sfx_hit.wav, sfx_hit_2.wav, sfx_hit_3.wav
sfx_bedrock_hit      암반 타격 (단단한 금속성)
sfx_break            블록 파괴
sfx_ore              광석(석탄·철·금) 획득
sfx_gem              보석 획득
sfx_blast            다이너마이트 폭발
sfx_bedrock_appear   암반 등장 (25m마다)
sfx_bedrock_break    암반 돌파
sfx_upgrade          강화 구매 (기본·영구 강화)
sfx_gacha            도구 뽑기
sfx_merge            도구 합성
sfx_rebirth          환생
sfx_click            UI 버튼 클릭
bgm_main             BGM (반복 재생)

음량·피치 흔들림·최소 간격·동시 재생 수는 SoundLibrary 인스펙터에서 소리마다 조정합니다.

── 현재 들어 있는 파일 (모두 Kenney, kenney.nl · CC0 1.0, 출처 표기 의무 없음) ──
sfx_hit, _2, _3        Impact Sounds    impactMining_000~002
sfx_break, _2          Impact Sounds    impactSoft_medium_000~001
sfx_bedrock_hit, _2    Impact Sounds    impactMetal_light_001~002
sfx_ore, _2            Casino Audio     chips-collide-1~2
sfx_gem                Digital Audio    threeTone1
sfx_blast              Sci-fi Sounds    explosionCrunch_000
sfx_bedrock_appear     Sci-fi Sounds    lowFrequency_explosion_001
sfx_bedrock_break      Sci-fi Sounds    explosionCrunch_002
sfx_upgrade            Interface Sounds confirmation_001
sfx_gacha              Digital Audio    phaserUp3
sfx_merge              Digital Audio    powerUp7
sfx_rebirth            Music Jingles    jingles_NES00
sfx_click              Interface Sounds click_001
bgm_main               사용자가 직접 넣은 파일 (bgm_main.mp3)
