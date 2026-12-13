# Core gameplay
1. Открой Assets/Abandoned_Asylum/Show.unity. Выдели Player и нажми Horror Tools > Setup Selected Player. Сохрани сцену.
2. Horror Tools > Create Key Pickup. Перемести куб на стол. У первой запертой двери включи Is Locked и назначь Item Data из Assets/Items в Required Key.
3. Horror Tools > Create Readable Note. Помести записку за первой дверью. Код по умолчанию 0427.
4. Horror Tools > Create Code Lock. Помести куб рядом со второй дверью, назначь Target Door. У второй двери включи Is Locked, Required Key оставь пустым. Код 0427 можно менять одновременно с запиской. После решения F открывает дверь.
5. Next Objective у записки и замка задаёт следующую цель. ObjectiveManager на Player задаёт начальную. ObjectiveTrigger требует Collider с Is Trigger.
6. Horror Tools > Validate Scene, затем Play. F — взаимодействие, E — фонарь, Tab — инвентарь, Esc — закрытие окна. При открытом окне игра приостановлена.
7. Проверь: дверь без ключа закрыта, ключ исчезает и появляется в инвентаре, первая дверь отпирается, записка сохраняется в журнале, неверный код отклонён, правильный отпирает вторую дверь, Esc возвращает управление.
Сцена, коллайдеры, NavMesh и Animator не изменены. UI временный IMGUI; сохранений между запусками нет. Компиляция и Play Mode не проверены. Для сборки добавь Show в Build Profiles, если требуется.
