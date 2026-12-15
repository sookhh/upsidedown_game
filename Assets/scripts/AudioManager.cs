using UnityEngine;

public class AudioManager : MonoBehaviour
{
    private static AudioManager _instance;
    public static AudioManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Object.FindFirstObjectByType<AudioManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("AudioManager");
                    _instance = go.AddComponent<AudioManager>();
                }
            }
            return _instance;
        }
    }

    [Header("남성 캐릭터 보이스 (사용자 음향 파일 자동 연동)")]
    public AudioClip jumpVoice;        // 점프 (male_jump)
    public AudioClip doubleJumpVoice;  // 2단 점프 (male_double_jump 또는 male_jump)
    public AudioClip crouchVoice;      // 슬라이딩/숙이기 (male_slide 또는 male_crouch)
    public AudioClip hitVoice;         // 피격 (male_hit)
    public AudioClip dieVoice;         // 사망 (male_die)
    public AudioClip heartVoice;       // 하트 획득 (male_heart)
    [Header("경고 효과음")]
    public AudioClip sirenClip;

    [Header("배경음악 (BGM)")]
    public AudioClip bgmClip;          // background_sound

    [Header("볼륨 설정")]
    [Range(0f, 1f)] public float voiceVolume = 1.0f;
    [Range(0f, 1f)] public float bgmVolume = 0.6f;
    [Range(0f, 1f)] public float sirenVolume = 0.7f;

    private AudioSource sfxSource;
    private AudioSource bgmSource;
    private AudioSource sirenSource;

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // 오디오 소스 컴포넌트 자동 설정
        EnsureAudioSources();

        // 사용자 음향 파일 자동 로드 및 연결
        LoadDefaultClips();

        // 배경음악(BGM) 자동 재생
        if (bgmClip != null && bgmSource != null && !bgmSource.isPlaying)
        {
            bgmSource.clip = bgmClip;
            bgmSource.volume = bgmVolume;
            bgmSource.loop = true;
            bgmSource.Play();
        }
    }

    private void EnsureAudioSources()
    {
        if (sfxSource == null)
        {
            AudioSource[] sources = gameObject.GetComponents<AudioSource>();
            if (sources.Length > 0) sfxSource = sources[0];
            else sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }

        if (bgmSource == null)
        {
            AudioSource[] sources = gameObject.GetComponents<AudioSource>();
            if (sources.Length > 1) bgmSource = sources[1];
            else
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.playOnAwake = false;
                bgmSource.loop = true;
                bgmSource.volume = bgmVolume;
            }
        }
    }

    public void LoadDefaultClips()
    {
        // 사용자가 넣은 5개 파일명 자동 매핑: male_jump, male_slide, male_hit, male_die, male_heart
        if (jumpVoice == null)
            jumpVoice = Resources.Load<AudioClip>("Sounds/male_jump");

        if (bgmClip == null)
            bgmClip = Resources.Load<AudioClip>("Sounds/background_sound");

        if (doubleJumpVoice == null)
        {
            doubleJumpVoice = Resources.Load<AudioClip>("Sounds/male_double_jump");
            if (doubleJumpVoice == null) doubleJumpVoice = jumpVoice;
        }

        if (crouchVoice == null)
        {
            crouchVoice = Resources.Load<AudioClip>("Sounds/male_slide");
            if (crouchVoice == null) crouchVoice = Resources.Load<AudioClip>("Sounds/male_crouch");
        }

        if (hitVoice == null)
            hitVoice = Resources.Load<AudioClip>("Sounds/male_hit");

        if (dieVoice == null)
            dieVoice = Resources.Load<AudioClip>("Sounds/male_die");

        if (heartVoice == null)
            heartVoice = Resources.Load<AudioClip>("Sounds/male_heart");
        if (sirenClip == null)
            sirenClip = Resources.Load<AudioClip>("Sounds/siren");

        Debug.Log($"[AudioManager] 사용자 음향 연결 완료! " +
            $"점프: {(jumpVoice != null ? jumpVoice.name : "미연결")}, " +
            $"슬라이드: {(crouchVoice != null ? crouchVoice.name : "미연결")}, " +
            $"피격: {(hitVoice != null ? hitVoice.name : "미연결")}, " +
            $"사망: {(dieVoice != null ? dieVoice.name : "미연결")}, " +
            $"하트: {(heartVoice != null ? heartVoice.name : "미연결")}");
    }

    // 1. 뛸 때
    public void PlayJump()
    {
        if (jumpVoice == null) LoadDefaultClips();
        PlaySound(jumpVoice, voiceVolume, 1.0f);
    }

    // 2단 점프 시
    public void PlayDoubleJump()
    {
        AudioClip clip = doubleJumpVoice != null ? doubleJumpVoice : jumpVoice;
        if (clip == null) LoadDefaultClips();
        clip = doubleJumpVoice != null ? doubleJumpVoice : jumpVoice;
        PlaySound(clip, voiceVolume, 1.0f);
    }

    // 2. 숙일 때 (슬라이딩)
    public void PlayCrouch()
    {
        if (crouchVoice == null) LoadDefaultClips();
        PlaySound(crouchVoice, voiceVolume, 1.0f);
    }

    // 3. 피격 시
    public void PlayHit()
    {
        if (hitVoice == null) LoadDefaultClips();
        PlaySound(hitVoice, voiceVolume, 1.0f);
    }

    // 4. 죽을 때
    public void PlayDie()
    {
        if (dieVoice == null) LoadDefaultClips();
        PlaySound(dieVoice, voiceVolume, 1.0f);
    }

    // 5. 하트 획득 시
    public void PlayHeart()
    {
        if (heartVoice == null) LoadDefaultClips();
        PlaySound(heartVoice, voiceVolume, 1.0f);
    }

    public void PlaySound(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return;
        EnsureAudioSources();
        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(clip, volume);
    }

    public void PlayBGM(AudioClip bgm)
    {
        if (bgm == null) return;
        EnsureAudioSources();
        bgmSource.clip = bgm;
        bgmSource.volume = bgmVolume;
        bgmSource.Play();
    }
    // 경고 사이렌 재생 (반복)
    public void PlaySiren()
    {
        if (sirenClip == null) LoadDefaultClips();
        if (sirenClip == null)
        {
            Debug.LogWarning("[AudioManager] siren 파일을 찾지 못했어요. Resources/Sounds/siren 이름과 위치를 확인하세요.");
            return;
        }

        EnsureAudioSources();
        if (sirenSource == null)
        {
            sirenSource = gameObject.AddComponent<AudioSource>();
            sirenSource.playOnAwake = false;
        }

        sirenSource.clip = sirenClip;
        sirenSource.volume = sirenVolume;
        sirenSource.loop = true;
        sirenSource.Play();
    }

    // 경고 사이렌 정지
    public void StopSiren()
    {
        if (sirenSource != null) sirenSource.Stop();
    }
}
