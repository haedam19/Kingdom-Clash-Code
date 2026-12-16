using UnityEngine;

/// <summary>
/// 보스의 사운드 설정을 보관하고 스킬 및 Animation Event의 재생 요청을 처리합니다.
/// </summary>
[DisallowMultipleComponent]
public class BossAudio : AIAudio
{
    [Header("등장")]
    [SerializeField] private Sound entrance = new Sound();

    [Header("퇴각")]
    [SerializeField] private Sound retreat = new Sound();

    [Header("1번 스킬: 3단 베기")]
    [SerializeField] private Sound firstStrike = new Sound();
    [SerializeField] private Sound secondStrike = new Sound();
    [SerializeField] private Sound thirdStrike = new Sound();

    [Header("2·3번 스킬: 순간 이동 및 베기")]
    [SerializeField] private Sound teleport = new Sound();
    [SerializeField] private Sound teleportAttack = new Sound();

    [Header("엑스트라 스킬: 발사체 공격")]
    [SerializeField] private Sound projectileAttack = new Sound();

    public void PlayEntrance()
    {
        Play(entrance);
    }

    public void PlayRetreat()
    {
        Play(retreat);
    }

    /// <summary>0, 1, 2 순서로 첫 번째, 두 번째, 세 번째 베기 소리를 재생합니다.</summary>
    public void PlayTripleStrike(int strikeIndex)
    {
        switch (strikeIndex)
        {
            case 0:
                Play(firstStrike);
                break;
            case 1:
                Play(secondStrike);
                break;
            case 2:
                Play(thirdStrike);
                break;
        }
    }

    public void PlayTeleport()
    {
        Play(teleport);
    }

    public void PlayTeleportAttack()
    {
        Play(teleportAttack);
    }

    public void PlayProjectileAttack()
    {
        Play(projectileAttack);
    }
}
