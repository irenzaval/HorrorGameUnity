using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(PlayerInteraction),typeof(InventoryManager),typeof(ObjectiveManager))]
public class GameplayUI : MonoBehaviour {
    public static GameplayUI Instance {get;private set;}
    public static bool IsModal=>Instance!=null&&Instance.mode!=Mode.None;
    enum Mode {None,Inventory,Note,Keypad,FuseBox,Complete,Dead,Pattern,Assembly,Main,Pause,Settings}
    Mode mode,settingsReturn;
    [Header("Presentation")]
    public string gameTitle="ASYLUM";
    public bool showMainMenuOnStart=true;
    public Texture2D menuBackground;
    public Font interfaceFont;
    bool oldAudioPause;
    int inventorySelection;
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
    GUIStyle title,body,centered,button,muted,heading;
    static readonly Color Ink=new Color(.91f,.89f,.83f,1f);
    static readonly Color Accent=new Color(.72f,.28f,.24f,1f);
    Texture2D buttonNormal,buttonHover,buttonActive;
    Texture2D Solid(Color c){var t=new Texture2D(1,1);t.SetPixel(0,0,c);t.Apply();return t;}
    void Fill(Rect r,Color c){Color previous=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=previous;}
    void InitStyle(){
        if(title!=null)return;
        title=new GUIStyle(GUI.skin.label){fontSize=28,fontStyle=FontStyle.Bold,wordWrap=true};title.normal.textColor=Ink;
        body=new GUIStyle(GUI.skin.label){fontSize=17,wordWrap=true};body.normal.textColor=Ink;
        centered=new GUIStyle(body){alignment=TextAnchor.MiddleCenter};
        muted=new GUIStyle(body){fontSize=14};muted.normal.textColor=new Color(.67f,.66f,.62f);
        heading=new GUIStyle(title){fontSize=54};
        buttonNormal=Solid(new Color(.16f,.17f,.17f));buttonHover=Solid(new Color(.31f,.20f,.19f));buttonActive=Solid(new Color(.42f,.22f,.19f));
        button=new GUIStyle(GUI.skin.button){fontSize=17,padding=new RectOffset(12,12,5,5),margin=new RectOffset(3,3,3,3)};
        button.normal.background=buttonNormal;button.hover.background=buttonHover;button.active.background=buttonActive;
        button.normal.textColor=Ink;button.hover.textColor=Color.white;button.active.textColor=Color.white;button.focused.textColor=Ink;
        if(interfaceFont!=null){title.font=interfaceFont;body.font=interfaceFont;centered.font=interfaceFont;muted.font=interfaceFont;heading.font=interfaceFont;button.font=interfaceFont;}
    }
    bool Btn(string text,params GUILayoutOption[] options)=>GUILayout.Button(text,button,options);
    void Awake(){
        if(Instance!=null&&Instance!=this){Destroy(this);return;}
        Instance=this;interaction=GetComponent<PlayerInteraction>();movement=GetComponent<PlayerMovement>();flashlight=GetComponentInChildren<Flashlight>(true);
    }
    void Start()
    {
        GamePreferences.Apply();
        if(showMainMenuOnStart) Open(Mode.Main);
    }
    public static void Notify(string text){if(Instance==null){Debug.Log(text);return;}Instance.notice=text;Instance.noticeUntil=Time.unscaledTime+3f;}
    void Update(){
        if(mode==Mode.Complete || mode==Mode.Dead || mode==Mode.Main) return;
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(mode==Mode.Settings){GamePreferences.Save();Open(settingsReturn);}
            else if(mode==Mode.None)Open(Mode.Pause);
            else Close();
            return;
        }
        if(Input.GetKeyDown(KeyCode.Tab)){if(mode==Mode.None)Open(Mode.Inventory);else if(mode==Mode.Inventory)Close();}
    }
    void Open(Mode next){
        if(mode==Mode.None){
            oldAudioPause=AudioListener.pause;AudioListener.pause=true;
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
        GamePreferences.Save();AudioListener.pause=oldAudioPause;
        mode=Mode.None;activeLock=null;activeNote=null;activeFuseBox=null;activePattern=null;activeAssembly=null;
        Time.timeScale=oldTimeScale;Cursor.lockState=oldLock;Cursor.visible=oldVisible;
        if(movement!=null)movement.enabled=movementWasEnabled;if(flashlight!=null)flashlight.enabled=flashlightWasEnabled;
    }
    void OnDisable(){if(Instance==this)Close();}
    void OnDestroy(){if(Instance==this){Close();Instance=null;}if(buttonNormal!=null)Destroy(buttonNormal);if(buttonHover!=null)Destroy(buttonHover);if(buttonActive!=null)Destroy(buttonActive);}
    void OnGUI(){
        InitStyle();
        float s=Mathf.Min(Screen.width/960f,Screen.height/540f);if(s<=0)return;
        Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-960*s)/2,(Screen.height-540*s)/2,0),Quaternion.identity,new Vector3(s,s,1));
        if(mode==Mode.None){
            Fill(new Rect(478,268,4,4),Ink);
            string prompt=interaction!=null?interaction.GetCurrentPrompt():"";
            if(!string.IsNullOrEmpty(prompt)){Fill(new Rect(270,301,420,39),new Color(.035f,.04f,.04f,.88f));GUI.Label(new Rect(270,301,420,39),prompt,centered);}
            if(ObjectiveManager.Instance!=null){Fill(new Rect(20,18,3,54),Accent);GUI.Label(new Rect(32,14,500,24),"ТЕКУЩАЯ ЦЕЛЬ",muted);GUI.Label(new Rect(32,36,520,55),ObjectiveManager.Instance.Current,body);}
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
            if(mode==Mode.Main||mode==Mode.Dead||mode==Mode.Complete){if(menuBackground!=null)GUI.DrawTexture(new Rect(0,0,960,540),menuBackground,ScaleMode.ScaleAndCrop);Fill(new Rect(0,0,960,540),new Color(.015f,.018f,.018f,.91f));}
            else Fill(new Rect(0,0,960,540),new Color(0,0,0,.62f));
            Fill(new Rect(170,45,620,450),new Color(.065f,.07f,.07f,.98f));Fill(new Rect(170,45,620,3),Accent);
            GUILayout.BeginArea(new Rect(195,65,570,410));
            if(mode!=Mode.Complete && mode!=Mode.Dead && mode!=Mode.Main && mode!=Mode.Settings && Btn("Закрыть (Esc)",GUILayout.Height(30))){Close();GUILayout.EndArea();GUI.matrix=old;return;}
            switch(mode){case Mode.Inventory:DrawInventory();break;case Mode.Note:DrawNote();break;case Mode.Keypad:DrawKeypad();break;case Mode.FuseBox:DrawFuseBox();break;case Mode.Complete:DrawComplete();break;case Mode.Dead:DrawDeath();break;case Mode.Pattern:DrawPattern();break;case Mode.Assembly:DrawAssembly();break;case Mode.Main:DrawMain();break;case Mode.Pause:DrawPause();break;case Mode.Settings:DrawSettings();break;}
            GUILayout.EndArea();
        }
        if(Time.unscaledTime<noticeUntil){Fill(new Rect(180,500,600,35),new Color(.03f,.03f,.03f,.92f));GUI.Label(new Rect(180,500,600,35),notice,centered);}
        GUI.matrix=old;
    }
    void DrawInventory(){
        GUILayout.Label("ИНВЕНТАРЬ",title);
        var inv=InventoryManager.Instance;
        scroll=GUILayout.BeginScrollView(scroll);
        if(inv==null||inv.GetItems().Count==0)GUILayout.Label("Предметов пока нет",muted);
        else
        {
            var items=inv.GetItems();
            inventorySelection=Mathf.Clamp(inventorySelection,0,items.Count-1);
            for(int i=0;i<items.Count;i+=3)
            {
                GUILayout.BeginHorizontal();
                for(int j=i;j<Mathf.Min(i+3,items.Count);j++)
                {
                    var item=items[j];
                    if(item==null)continue;
                    var content=item.icon!=null?new GUIContent(item.itemName,item.icon.texture):new GUIContent(item.itemName);
                    Color old=GUI.color;
                    if(j==inventorySelection)GUI.color=new Color(1f,.77f,.68f);
                    if(GUILayout.Button(content,button,GUILayout.Width(178),GUILayout.Height(55)))inventorySelection=j;
                    GUI.color=old;
                }
                GUILayout.EndHorizontal();
            }
            var selectedItem=items[inventorySelection];
            if(selectedItem!=null){GUILayout.Label(selectedItem.itemName,title);GUILayout.Label(selectedItem.description,body);}
        }
        GUILayout.Space(10);GUILayout.Label("НАЙДЕННЫЕ ДОКУМЕНТЫ",title);
        if(journal.Count==0)GUILayout.Label("Документов пока нет",muted);
        NotePickup selected=null;
        foreach(var note in journal)if(note!=null&&Btn(note.title,GUILayout.Height(32)))selected=note;
        GUILayout.EndScrollView();
        if(selected!=null)ReadNote(selected);
    }
    void DrawMain()
    {
        GUILayout.Space(18);GUILayout.Label(gameTitle,heading);
        GUILayout.Label("ПСИХОЛОГИЧЕСКИЙ ХОРРОР  /  ГЛАВА 01",muted);
        GUILayout.Space(20);
        if(Btn("Новая игра",GUILayout.Height(46))){Close();return;}
        if(Btn("Настройки",GUILayout.Height(42))){settingsReturn=Mode.Main;Open(Mode.Settings);return;}
        if(Btn("Выход",GUILayout.Height(42)))Quit();
        GUILayout.Space(12);GUILayout.Label("Учебный проект  •  Unity",muted);
    }
    void DrawPause()
    {
        GUILayout.Label("ПАУЗА",title);GUILayout.Space(15);
        if(Btn("Продолжить",GUILayout.Height(42))){Close();return;}
        if(Btn("Настройки",GUILayout.Height(42))){settingsReturn=Mode.Pause;Open(Mode.Settings);return;}
        if(Btn("Начать заново",GUILayout.Height(42))){Restart();return;}
        if(Btn("Выход из игры",GUILayout.Height(42)))Quit();
    }
    void DrawSettings()
    {
        GUILayout.Label("НАСТРОЙКИ",title);GUILayout.Space(12);
        GUILayout.Label("Общая громкость   "+Mathf.RoundToInt(GamePreferences.Volume*100)+"%",body);
        float volume=GUILayout.HorizontalSlider(GamePreferences.Volume,0f,1f);
        if(!Mathf.Approximately(volume,GamePreferences.Volume))GamePreferences.SetVolume(volume);
        GUILayout.Space(14);
        GUILayout.Label("Чувствительность мыши   "+GamePreferences.Sensitivity.ToString("0.00")+"x",body);
        float sensitivity=GUILayout.HorizontalSlider(GamePreferences.Sensitivity,.25f,2f);
        if(!Mathf.Approximately(sensitivity,GamePreferences.Sensitivity))GamePreferences.SetSensitivity(sensitivity);
        GUILayout.Space(14);GUILayout.Label("WASD — движение  |  Shift — бег  |  F — действие",muted);
        GUILayout.Label("E — фонарик  |  Tab — инвентарь  |  Esc — пауза",muted);
        if(Btn("Сбросить настройки",GUILayout.Height(32)))GamePreferences.Reset();
        if(Btn("Назад",GUILayout.Height(38))){GamePreferences.Save();Open(settingsReturn);}
    }
    void Restart()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.buildIndex<0){Notify("Добавьте сцену в Build Profiles для перезапуска");return;}
        Close();
        UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex);
    }
    void Quit()
    {
        GamePreferences.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    void DrawNote(){
        if(activeNote==null){GUILayout.Label("Документ недоступен",body);return;}
        GUILayout.Label(activeNote.title,title);scroll=GUILayout.BeginScrollView(scroll);GUILayout.Label(activeNote.body,body);GUILayout.EndScrollView();
        if(Btn("К инвентарю",GUILayout.Height(32)))Open(Mode.Inventory);
    }
    void DrawKeypad(){
        if(activeLock==null){GUILayout.Label("Замок недоступен",body);return;}
        GUILayout.Label("Кодовый замок",title);GUILayout.Label(digits.Length==0?"—":digits,centered);
        for(int row=0;row<3;row++){GUILayout.BeginHorizontal();for(int col=1;col<=3;col++){string d=(row*3+col).ToString();if(Btn(d,GUILayout.Height(44)))Append(d);}GUILayout.EndHorizontal();}
        GUILayout.BeginHorizontal();if(Btn("Сброс",GUILayout.Height(44))){digits="";feedback="";}if(Btn("0",GUILayout.Height(44)))Append("0");
        bool submit=Btn("Ввод",GUILayout.Height(44));GUILayout.EndHorizontal();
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
            if(Btn(slot.installed?"Установлен":"Вставить",GUILayout.Height(36),GUILayout.Width(160)))
                feedback=activeFuseBox.TryInstall(i)?"Предохранитель установлен":"Нет нужного предохранителя";
            GUI.enabled=previous;
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();
        bool before=GUI.enabled;GUI.enabled=before&&activeFuseBox.CanPower;
        bool power=Btn("Восстановить питание",GUILayout.Height(45));GUI.enabled=before;
        if(power&&activeFuseBox.TryPower()){Close();Notify("Электропитание восстановлено");return;}
        GUILayout.Label(feedback,centered);
    }
    void DrawComplete()
    {
        GUILayout.Space(20);GUILayout.Label("ВЫ ВЫЖИЛИ",heading);
        GUILayout.Label("ГЛАВА 01  /  ЗАВЕРШЕНА",muted);
        GUILayout.Space(14);GUILayout.Label(completionMessage,body);
        GUILayout.Space(14);
        if(Btn("Начать заново",GUILayout.Height(45))){Restart();return;}
        if(Btn("Выход",GUILayout.Height(38)))Quit();
    }
    void DrawDeath()
    {
        GUILayout.Space(20);GUILayout.Label("ВАС ПОЙМАЛИ",heading);
        GUILayout.Label("ГЛАВА 01  /  ПОРАЖЕНИЕ",muted);
        GUILayout.Space(14);GUILayout.Label("Вы не успели скрыться от существа.",body);
        GUILayout.Space(14);
        if(Btn("Попробовать снова",GUILayout.Height(45))){Restart();return;}
        if(Btn("Выход",GUILayout.Height(38)))Quit();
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
                if(Btn(activePattern.choices[j],GUILayout.Height(32))){activePattern.Select(j);feedback="";}
                GUI.enabled=was;
            }
            GUILayout.EndHorizontal();
        }
        if(GUILayout.Button("Сброс",GUILayout.Height(30))){activePattern.ResetAttempt();feedback="";}
        bool previous=GUI.enabled;GUI.enabled=previous&&activePattern.Count==activePattern.RequiredCount;
        bool submit=Btn("Проверить",GUILayout.Height(36));GUI.enabled=previous;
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
        bool submit=Btn("Соединить предметы",GUILayout.Height(45));GUI.enabled=previous;
        if(submit&&activeAssembly.Assemble()){Close();Notify("Предмет собран: "+recipe.result.itemName);return;}
        GUILayout.Label(activeAssembly.CanAssemble?"Все компоненты найдены":"Найдите необходимые компоненты",centered);
    }
    void Append(string d){if(digits.Length<activeLock.CodeLength)digits+=d;feedback="";}
}