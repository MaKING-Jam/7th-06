using MakingJam.Ending;
using UnityEngine;
using UnityEngine.Serialization;

// 일반 모드 엔딩 화면. GameManager.GetGrade()의 번호로 패널 하나를 켜고,
// 그 위에 엔딩별 그림(EndingDecor)과 아래 바(EndingDock·EndingButtons)를 얹고 효과음(EndingSound)을 울린다.
public class EndingScene : MonoBehaviour
{
    [SerializeField] GameObject[] panels;
    // 엔딩 아래 남색 바. 예전에는 점수 글자만 담던 패널이라 직렬화 이름과 타입을 이어받는다.
    [SerializeField, FormerlySerializedAs("text_score")] GameObject dock;

    EndingDock score;
    EndingButtons buttons;
    EndingSound sound;

    public void Bind(EndingActions actions)
    {
        Build();
        buttons.Bind(actions);
    }

    public void ShowEnding(int id, int strikes)
    {
        if (id < 0 || id >= panels.Length) return;
        Build();
        HideEnding();
        EndingDecor.Apply(panels[id], EndingStory.Of(id));
        panels[id].SetActive(true);
        dock.SetActive(true);
        // 바는 패널보다 뒤에 그려야 위에 보인다.
        dock.transform.SetAsLastSibling();
        score.Show((int)PlayerInfo.score, strikes);
        buttons.Show(id == EndingStory.RankS);
        sound.Play(id, (int)PlayerInfo.score);
    }

    public void HideEnding()
    {
        if (sound) sound.Stop();
        foreach (var panel in panels) panel.SetActive(false);
        if (dock) dock.SetActive(false);
    }

    void Build()
    {
        if (score) return;
        var bar = (RectTransform)dock.transform;
        score = EndingDock.Build(bar);
        buttons = EndingButtons.Build(bar);
        sound = EndingSound.Attach(gameObject);
    }
}
