이 폴더에 소리 파일을 넣고 Unity 메뉴 DigDeep > 소리 파일 연결 을 누르면
SoundLibrary(Assets/_Project/ScriptableObjects/SoundLibrary.asset)에 자동으로 꽂힙니다.
(씬을 다시 빌드해도 자동 연결됩니다.) 파일이 없는 소리는 조용히 건너뜁니다.

확장자는 wav / ogg / mp3 아무거나. 하위 폴더도 찾습니다.
같은 소리를 여러 개 넣으면(_2, _3 ...) 재생할 때마다 무작위로 하나를 고릅니다.

sfx_hit              (지금은 쓰지 않음) 공통 블록 타격 - 일반 블록은 도구별 소리로 대신한다
sfx_pickaxe          곡괭이가 블록에 닿는 순간
sfx_shovel           삽이 흙에 박히는 순간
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
sfx_drill            드릴로 파는 동안 반복 (끝과 처음이 이어지는 소리)
bgm_main             BGM (반복 재생)

음량·피치 흔들림·최소 간격·동시 재생 수는 SoundLibrary 인스펙터에서 소리마다 조정합니다.

── 현재 들어 있는 파일 (따로 적지 않은 것은 Kenney, kenney.nl · CC0 1.0, 출처 표기 의무 없음) ──
sfx_hit, _2, _3        Impact Sounds    impactMining_000~002
sfx_break, _2          Impact Sounds    impactSoft_medium_000~001
sfx_bedrock_hit, _2    Impact Sounds    impactMetal_light_001~002
sfx_ore, _2            Casino Audio     chips-collide-1~2
sfx_gem                Digital Audio    threeTone1
sfx_blast              사용자가 가져온 파일 (explosion.wav, 0.6초로 잘라 끝을 페이드)
sfx_bedrock_appear     Sci-fi Sounds    lowFrequency_explosion_001
sfx_bedrock_break      Sci-fi Sounds    explosionCrunch_002
sfx_upgrade            Interface Sounds confirmation_001
sfx_gacha              Digital Audio    phaserUp3
sfx_merge              Digital Audio    powerUp7
sfx_rebirth            Music Jingles    jingles_NES00
sfx_click              Interface Sounds click_001
sfx_drill              직접 합성 (모터 + 돌 갈리는 소리를 파이썬으로 생성, 반복용)
sfx_pickaxe, _2, _3    직접 합성 (돌을 찍는 '칵', 파이썬으로 생성)
sfx_shovel, _2, _3     직접 합성 (흙에 박히는 '푹', 파이썬으로 생성)
bgm_main               사용자가 직접 넣은 파일 (bgm_main.mp3)
