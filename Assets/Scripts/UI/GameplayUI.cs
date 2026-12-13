using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(PlayerInteraction),typeof(InventoryManager),typeof(ObjectiveManager))]
public class GameplayUI : MonoBehaviour {
    public static GameplayUI Instance {get;private set;}
    public static bool IsModal=>Instance!=null&&Instance.mode!=Mode.None;
    enum Mode {None,Inventory,Note,Keypad,FuseBox,Complete,Dead,Pattern,Assembly}
    Mode mode;
    PlayerInteraction interaction;
    PlayerMovement movement;
    Flashlight flashlight;
    bool movementWasEnabled,flashlightWasEnabled;
    float oldTimeScale,noticeUntil;
    CursorLockMode oldLock;
    bool oldVisible;
    string notice="",digits="",feedback="";
    CodeLock activeLock;
    PatternPuzzle activePattern;
    AssemblyStation activeAssembly;
    FuseBox activeFuseBox;
    string completionMessage = "";
    NotePickup activeNote;
    readonly List<NotePickup> journal=new List<NotePickup>();
    Vector2 scroll;
    GUIStyle title,body,centered;
    void Awake(){
        if(Instance!=null&&Instance!=this){Destroy(this);return;}
        Instance=this;interaction=GetComponent<PlayerInteraction>();movement=GetComponent<PlayerMovement>();flashlight=GetComponentInChildren<Flashlight>(true);
    }
    public static void Notify(string text){if(Instance==null){Debug.Log(text);return;}Instance.notice=text;Instance.noticeUntil=Time.unscaledTime+3f;}
    void Update(){
        if(mode==Mode.Complete || mode==Mode.Dead) return;
        if(Input.GetKeyDown(KeyCode.Escape)&&IsModal){Close();return;}
        if(Input.GetKeyDown(KeyCode.Tab)){if(mode==Mode.None)Open(Mode.Inventory);else if(mode==Mode.Inventory)Close();}
    }
    void Open(Mode next){
        if(mode==Mode.None){
            oldTimeScale=Time.timeScale;oldLock=Cursor.lockState;oldVisible=Cursor.visible;
            movementWasEnabled=movement!=null&&movement.enabled;flashlightWasEnabled=flashlight!=null&&flashlight.enabled;
            if(movement!=null)movement.enabled=false;if(flashlight!=null)flashlight.enabled=false;
            Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        mode=next;scroll=Vector2.zero;
    }
    public void ReadNote(NotePickup note){if(note==null)return;if(!journal.Contains(note))journal.Add(note);activeNote=note;Open(Mode.Note);}
    public void OpenLock(CodeLock target){if(target==null||target.IsSolved)return;activeLock=target;digits="";feedback="";Open(Mode.Keypad);}
    public void OpenFuseBox(FuseBox box)
    {
        if(box==null || box.IsPowered || !box.IsConfigured) return;
        activeFuseBox=box; feedback=""; Open(Mode.FuseBox);
    }
    public void OpenPattern(PatternPuzzle puzzle)
    {
        if(puzzle==null||puzzle.IsSolved||!puzzle.IsConfigured)return;
        activePattern=puzzle;feedback="";Open(Mode.Pattern);
    }
    public void OpenAssembly(AssemblyStation station)
    {
        if(station==null||station.IsAssembled||!station.IsConfigured)return;
        activeAssembly=station;feedback="";Open(Mode.Assembly);
    }
    public void CompleteLevel(string message)
    {
        completionMessage=message; Open(Mode.Complete);
    }
    public void GameOver()
    {
        if(mode==Mode.Complete || mode==Mode.Dead) return;
        Open(Mode.Dead);
    }
    void Close(){
        if(mode==Mode.None)return;
        mode=Mode.None;activeLock=null;activeNote=null;activeFuseBox=null;activePattern=null;activeAssembly=null;
        Time.timeScale=oldTimeScale;Cursor.lockState=oldLock;Cursor.visible=oldVisible;
        if(movement!=null)movement.enabled=movementWasEnabled;if(flashlight!=null)flashlight.enabled=flashlightWasEnabled;
    }
    void OnDisable(){if(Instance==this)Close();}
    void OnDestroy(){if(Instance==this){Close();Instance=null;}}
    void OnGUI(){
        if(title==null){title=new GUIStyle(GUI.skin.label){fontSize=28,fontStyle=FontStyle.Bold,wordWrap=true};body=new GUIStyle(GUI.skin.label){fontSize=18,wordWrap=true};centered=new GUIStyle(body){alignment=TextAnchor.MiddleCenter};}
        float s=Mathf.Min(Screen.width/960f,Screen.height/540f);if(s<=0)return;
        Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-960*s)/2,(Screen.height-540*s)/2,0),Quaternion.identity,new Vector3(s,s,1));
        if(mode==Mode.None){
            GUI.Label(new Rect(465,255,30,30),"+",centered);
            GUI.Label(new Rect(180,300,600,45),interaction!=null?interaction.GetCurrentPrompt():"",centered);
            if(ObjectiveManager.Instance!=null)GUI.Label(new Rect(20,18,520,70),"Цель: "+ObjectiveManager.Instance.Current,body);
            GUI.Label(new Rect(20,500,400,32),"Tab — инвентарь | Shift — бег",body);
            if(movement!=null)
            {
                float fraction=Mathf.Clamp01(movement.Stamina/Mathf.Max(1f,movement.maxStamina));
                GUI.Label(new Rect(20,455,260,25),"Выносливость",body);
                Color color=GUI.color;
                GUI.color=new Color(.18f,.18f,.18f,.9f);GUI.DrawTexture(new Rect(20,480,180,9),Texture2D.whiteTexture);
                GUI.color=new Color(.75f,.78f,.65f,.95f);GUI.DrawTexture(new Rect(20,480,180*fraction,9),Texture2D.whiteTexture);
                GUI.color=color;
                if(movement.IsHidden)GUI.Label(new Rect(180,340,600,40),"Вы в укрытии. F — выйти",centered);
            }
        }else{
            GUI.Box(new Rect(170,45,620,450),"");
            GUILayout.BeginArea(new Rect(195,65,570,410));
            if(mode!=Mode.Complete && mode!=Mode.Dead && GUILayout.Button("Закрыть (Esc)",GUILayout.Height(30))){Close();GUILayout.EndArea();GUI.matrix=old;return;}
            switch(mode){case Mode.Inventory:DrawInventory();break;case Mode.Note:DrawNote();break;case Mode.Keypad:DrawKeypad();break;case Mode.FuseBox:DrawFuseBox();break;case Mode.Complete:DrawComplete();break;case Mode.Dead:DrawDeath();break;case Mode.Pattern:DrawPattern();break;case Mode.Assembly:DrawAssembly();break;}
            GUILayout.EndArea();
        }
        if(Time.unscaledTime<noticeUntil)GUI.Label(new Rect(180,460,600,45),notice,centered);
        GUI.matrix=old;
    }
    void DrawInventory(){
        GUILayout.Label("Инвентарь",title);scroll=GUILayout.BeginScrollView(scroll);
        var inv=InventoryManager.Instance;
        if(inv!=null){if(inv.GetItems().Count==0)GUILayout.Label("Пока пусто",body);foreach(var item in inv.GetItems()){if(item==null)continue;GUILayout.Label(item.itemName,title);GUILayout.Label(item.description,body);}}
        GUILayout.Label("Документы",title);NotePickup selected=null;
        foreach(var note in journal)if(note!=null&&GUILayout.Button(note.title,GUILayout.Height(34)))selected=note;
        GUILayout.EndScrollView();if(selected!=null)ReadNote(selected);
    }
    void DrawNote(){
        if(activeNote==null){GUILayout.Label("Документ недоступен",body);return;}
        GUILayout.Label(activeNote.title,title);scroll=GUILayout.BeginScrollView(scroll);GUILayout.Label(activeNote.body,body);GUILayout.EndScrollView();
        if(GUILayout.Button("К инвентарю",GUILayout.Height(32)))Open(Mode.Inventory);
    }
    void DrawKeypad(){
        if(activeLock==null){GUILayout.Label("Замок недоступен",body);return;}
        GUILayout.Label("Кодовый замок",title);GUILayout.Label(digits.Length==0?"—":digits,centered);
        for(int row=0;row<3;row++){GUILayout.BeginHorizontal();for(int col=1;col<=3;col++){string d=(row*3+col).ToString();if(GUILayout.Button(d,GUILayout.Height(44)))Append(d);}GUILayout.EndHorizontal();}
        GUILayout.BeginHorizontal();if(GUILayout.Button("Сброс",GUILayout.Height(44))){digits="";feedback="";}if(GUILayout.Button("0",GUILayout.Height(44)))Append("0");
        bool submit=GUILayout.Button("Ввод",GUILayout.Height(44));GUILayout.EndHorizontal();
        if(submit){if(activeLock.TryCode(digits)){Close();Notify("Код принят");return;}digits="";feedback="Неверный код";}
        GUILayout.Label(feedback,centered);
    }
    void DrawFuseBox()
    {
        if(activeFuseBox==null || !activeFuseBox.IsConfigured){GUILayout.Label("Щиток недоступен",body);return;}
        GUILayout.Label("Распределительный щиток",title);
        GUILayout.Label("Установлено: "+activeFuseBox.InstalledCount+"/"+activeFuseBox.slots.Length,body);
        scroll=GUILayout.BeginScrollView(scroll);
        for(int i=0;i<activeFuseBox.slots.Length;i++)
        {
            var slot=activeFuseBox.slots[i];
            GUILayout.BeginHorizontal();
            GUILayout.Label(slot.label,body);
            bool previous=GUI.enabled;
            GUI.enabled=previous&&!slot.installed;
            if(GUILayout.Button(slot.installed?"Установлен":"Вставить",GUILayout.Height(36),GUILayout.Width(160)))
                feedback=activeFuseBox.TryInstall(i)?"Предохранитель установлен":"Нет нужного предохранителя";
            GUI.enabled=previous;
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();
        bool before=GUI.enabled;GUI.enabled=before&&activeFuseBox.CanPower;
        bool power=GUILayout.Button("Восстановить питание",GUILayout.Height(45));GUI.enabled=before;
        if(power&&activeFuseBox.TryPower()){Close();Notify("Электропитание восстановлено");return;}
        GUILayout.Label(feedback,centered);
    }
    void DrawComplete()
    {
        GUILayout.Label("Глава завершена",title);
        GUILayout.Label(completionMessage,body);
        if(GUILayout.Button("Начать заново",GUILayout.Height(45)))
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.buildIndex<0){Notify("Добавьте сцену в Build Profiles для перезапуска");return;}
            Close();
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex);
        }
    }
    void DrawDeath()
    {
        GUILayout.Label("Вас поймали",title);
        GUILayout.Label("Вы не успели скрыться от существа.",body);
        if(GUILayout.Button("Попробовать снова",GUILayout.Height(45)))
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.buildIndex<0){Notify("Добавьте сцену в Build Profiles для перезапуска");return;}
            Close();
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex);
        }
    }
    void DrawPattern()
    {
        if(activePattern==null||!activePattern.IsConfigured){GUILayout.Label("Панель недоступна",body);return;}
        GUILayout.Label(activePattern.puzzleTitle,title);
        GUILayout.Label(activePattern.Count+"/"+activePattern.RequiredCount,centered);
        GUILayout.Label(activePattern.Count==0?"—":activePattern.CurrentAttempt,centered);
        for(int i=0;i<activePattern.choices.Length;i+=2)
        {
            GUILayout.BeginHorizontal();
            for(int j=i;j<Mathf.Min(i+2,activePattern.choices.Length);j++)
            {
                bool was=GUI.enabled;GUI.enabled=was&&activePattern.Count<activePattern.RequiredCount;
                if(GUILayout.Button(activePattern.choices[j],GUILayout.Height(32))){activePattern.Select(j);feedback="";}
                GUI.enabled=was;
            }
            GUILayout.EndHorizontal();
        }
        if(GUILayout.Button("Сброс",GUILayout.Height(30))){activePattern.ResetAttempt();feedback="";}
        bool previous=GUI.enabled;GUI.enabled=previous&&activePattern.Count==activePattern.RequiredCount;
        bool submit=GUILayout.Button("Проверить",GUILayout.Height(36));GUI.enabled=previous;
        if(submit)
        {
            if(activePattern.Submit()){Close();Notify("Головоломка решена");return;}
            feedback="Неверная последовательность";
        }
        GUILayout.Label(feedback,centered);
    }
    void DrawAssembly()
    {
        if(activeAssembly==null||!activeAssembly.IsConfigured){GUILayout.Label("Верстак недоступен",body);return;}
        GUILayout.Label(activeAssembly.stationName,title);
        var recipe=activeAssembly.recipe;
        var inventory=InventoryManager.Instance;
        if(recipe.first.itemID==recipe.second.itemID)
            GUILayout.Label(recipe.first.itemName+" — "+(inventory==null?0:inventory.CountItem(recipe.first.itemID))+"/2",body);
        else
        {
            GUILayout.Label(recipe.first.itemName+" — "+(inventory!=null&&inventory.HasItem(recipe.first.itemID)?"есть":"нет"),body);
            GUILayout.Label(recipe.second.itemName+" — "+(inventory!=null&&inventory.HasItem(recipe.second.itemID)?"есть":"нет"),body);
        }
        GUILayout.Label("Результат: "+recipe.result.itemName,title);
        bool previous=GUI.enabled;GUI.enabled=previous&&activeAssembly.CanAssemble;
        bool submit=GUILayout.Button("Соединить предметы",GUILayout.Height(45));GUI.enabled=previous;
        if(submit&&activeAssembly.Assemble()){Close();Notify("Предмет собран: "+recipe.result.itemName);return;}
        GUILayout.Label(activeAssembly.CanAssemble?"Все компоненты найдены":"Найдите необходимые компоненты",centered);
    }
    void Append(string d){if(digits.Length<activeLock.CodeLength)digits+=d;feedback="";}
}