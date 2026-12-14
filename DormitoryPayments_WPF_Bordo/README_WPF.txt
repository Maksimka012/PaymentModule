WPF Desktop-клиент «АИС Общежитие ПАТ» (стиль «Академический бордо»)

Как запустить в Visual Studio:
1. Распакуй архив в отдельную папку (например, C:\Users\Admin\Desktop\PaymentModule\Desktop\).
2. Открой DormitoryPayments.Desktop.csproj в Visual Studio (или добавь существующий проект в свое решение API.sln).
   Никакие дополнительные NuGet-пакеты не нужны — все работает на стандартном .NET 10 WPF.
3. Сначала запусти свой проект API (чтобы он слушал https://localhost:7215), затем запусти DormitoryPayments.Desktop.
4. В окне входа в тестовом режиме (UseMockMode: true) введи empl_1 (админ), empl_4 (бухгалтер) или stud_11 (студент) и любой пароль.
