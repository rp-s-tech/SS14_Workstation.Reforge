## Справка Toolshed

command-help-usage = Использование:
command-help-invertible = Чтобы обратить действие команды, добавьте перед ней префикс «not».

## Команды, типы и сущности

command-description-tpto = Телепортирует указанные сущности к целевой сущности.
command-description-player-list = Возвращает список всех игровых сессий.
command-description-player-self = Возвращает текущую сессию игрока.
command-description-player-imm = Возвращает сессию игрока, указанного в аргументе.
command-description-player-entity = Возвращает сущности, связанные с переданными сессиями.
command-description-self = Возвращает сущность, к которой вы сейчас привязаны.
command-description-physics-velocity = Возвращает линейные скорости переданных сущностей.
command-description-physics-angular-velocity = Возвращает угловые скорости переданных сущностей.
command-description-buildinfo = Выводит сведения о сборке игры.
command-description-cmd-list = Выводит команды, доступные в текущей консоли клиента или сервера.
command-description-explain = Показывает описания и сигнатуры команд в выражении. Работает только с выражениями, которые удалось разобрать.
command-description-search = Ищет заданное значение во входных данных.
command-description-stopwatch = Измеряет время выполнения выражения.
command-description-types-consumers = Выводит все команды, которые принимают данные указанного типа.
command-description-types-tree = Показывает типы, к которым интерпретатор команд может привести входные данные с уточнением типа.
command-description-types-gettype = Возвращает тип входного значения.
command-description-types-fullname = Возвращает полное имя входного типа в CoreCLR.

## Операции с данными

command-description-as = Приводит входное значение к указанному типу. Используйте, когда интерпретатору нужна подсказка о типе.
command-description-count = Возвращает количество входных элементов в виде целого числа.
command-description-map = Применяет указанный блок к каждому входному элементу.
command-description-select = Выбирает N объектов или N% входных объектов. С префиксом «not» выбирает все объекты, кроме указанных N.
command-description-comp = Возвращает указанный компонент каждой переданной сущности. Пропускает сущности без этого компонента.
command-description-delete = Удаляет переданные сущности.
command-description-ent = Возвращает указанный идентификатор сущности.
command-description-entities = Возвращает все сущности на сервере.
command-description-paused = Фильтрует переданные сущности по состоянию паузы.
command-description-with = Фильтрует переданные сущности по наличию указанного компонента.
command-description-fuck = Вызывает исключение.
command-description-ecscomp-listty = Выводит все зарегистрированные типы компонентов.

## Каталоги, методы и службы

command-description-cd = Меняет текущий каталог сессии по указанному относительному или абсолютному пути.
command-description-ls-here = Выводит содержимое текущего каталога.
command-description-ls-in = Выводит содержимое каталога по указанному относительному или абсолютному пути.
command-description-methods-get = Возвращает все методы входного типа.
command-description-methods-overrides = Возвращает все методы, переопределённые во входном типе.
command-description-methods-overridesfrom = Возвращает методы указанного типа, переопределённые во входном типе.
command-description-cmd-moo = Задаёт важные вопросы.
command-description-cmd-descloc = Возвращает строку локализации описания команды.
command-description-cmd-getshim = Возвращает обёртку для выполнения команды.
command-description-help = Кратко объясняет, как пользоваться Toolshed.
command-description-ioc-registered = Возвращает все типы, зарегистрированные в IoCManager в текущем потоке. Обычно это игровой поток.
command-description-ioc-get = Возвращает экземпляр объекта, зарегистрированного в IoC.
command-description-loc-tryloc = Ищет перевод строки. Если перевод не найден, возвращает null.
command-description-loc-loc = Ищет перевод строки. Если перевод не найден, возвращает исходную строку.
command-description-physics-angular_velocity = Возвращает угловые скорости указанных сущностей.

## Переменные, фильтры и блоки

command-description-vars = Выводит список всех переменных, заданных в этой сессии.
command-description-any = Возвращает true, если во входных данных есть хотя бы одно значение, иначе false.
command-description-contains = Проверяет, содержит ли входная последовательность указанное значение.
command-description-ArrowCommand = Присваивает переменной входное значение.
command-description-isempty = Возвращает true, если входная последовательность пуста, иначе false.
command-description-isnull = Возвращает true, если входное значение равно null, иначе false.
command-description-unique = Удаляет повторяющиеся значения из входной последовательности.
command-description-where = Для последовательности IEnumerable<T> принимает блок T -> bool. Оставляет только те элементы, для которых блок возвращает true.
command-description-do = Применяет указанные команды старого формата к входной последовательности. Служит для совместимости с BQL.
command-description-named = Отбирает сущности по имени с помощью регулярного выражения ^selector$.
command-description-prototyped = Фильтрует переданные сущности по прототипу.
command-description-nearby = Возвращает список всех сущностей в заданном радиусе от переданных сущностей.
command-description-first = Возвращает первый элемент переданной последовательности.
command-description-splat = Создаёт список из N копий указанного блока, значения или переменной.
command-description-val = Приводит значение, блок или переменную к указанному типу. Позволяет обойти текущие ограничения переменных.
command-description-var = Возвращает содержимое переменной и пытается автоматически определить её тип. В составных командах, изменяющих переменную, может потребоваться команда «val».
command-description-actor-controlled = Фильтрует сущности по тому, управляет ли ими сейчас игрок.
command-description-actor-session = Возвращает сессии, связанные с переданными сущностями.
command-description-physics-parent = Возвращает родительские сущности для переданных сущностей.

command-description-emplace = Выполняет указанный блок для каждого входного значения, помещая его в переменную $value внутри блока.
    Для сущностей также доступны $wx, $wy, $proto, $desc, $name и $paused.
    О дополнительных переменных других типов см. документацию соответствующего типа.

## Операции над числами и сравнение

command-description-AddCommand = Складывает два числа.
command-description-SubtractCommand = Вычитает второе число из первого.
command-description-MultiplyCommand = Перемножает два числа.
command-description-DivideCommand = Делит первое число на второе.
command-description-min = Возвращает меньшее из двух значений.
command-description-max = Возвращает большее из двух значений.
command-description-BitAndCommand = Выполняет побитовое И.
command-description-bitor = Выполняет побитовое ИЛИ.
command-description-BitXorCommand = Выполняет побитовое исключающее ИЛИ.
command-description-neg = Меняет знак входного значения.
command-description-GreaterThanCommand = Сравнивает два значения по условию «больше» (x > y).
command-description-LessThanCommand = Сравнивает два значения по условию «меньше» (x < y).
command-description-GreaterThanOrEqualCommand = Сравнивает два значения по условию «больше или равно» (x >= y).
command-description-LessThanOrEqualCommand = Сравнивает два значения по условию «меньше или равно» (x <= y).
command-description-EqualCommand = Возвращает true, если входные значения равны.
command-description-NotEqualCommand = Возвращает true, если входные значения различны.

## Значения и последовательности

command-description-append = Добавляет значение в конец входной последовательности.
command-description-DefaultIfNullCommand = Заменяет null значением типа по умолчанию. Работает только для значимых типов.
command-description-OrValueCommand = Если входное значение равно null, возвращает указанное запасное значение.
command-description-DebugPrintCommand = Выводит значение для отладки и передаёт его дальше без изменений.
command-description-i = Целочисленная константа.
command-description-f = Константа с плавающей точкой.
command-description-s = Строковая константа.
command-description-b = Логическая константа.
command-description-join = Объединяет две последовательности в одну.
command-description-reduce = Сворачивает последовательность в одно значение с помощью указанного блока. Левый операнд передаётся неявно, правый доступен в переменной $value.
command-description-rep = Повторяет входное значение N раз, создавая последовательность.
command-description-take = Берёт первые N значений входной последовательности.

## Создание и перемещение сущностей

command-description-spawn-at = Создаёт сущность по указанным координатам.
command-description-spawn-on = Создаёт сущность в точке, где находится указанная сущность.
command-description-spawn-in = Создаёт сущность в указанном контейнере. Если она не помещается, оставляет её на месте контейнера.
command-description-spawn-attached = Создаёт сущность и привязывает её к указанной сущности с относительными координатами (0, 0).
command-description-mappos = Возвращает координаты сущности на текущей карте.
command-description-pos = Возвращает координаты сущности.
command-description-tp-coords = Телепортирует указанные сущности по заданным координатам.
command-description-tp-to = Телепортирует указанные сущности к целевой сущности.
command-description-tp-into = Телепортирует указанные сущности внутрь целевой и привязывает их к ней с относительными координатами (0, 0).

## Компоненты

command-description-comp-get = Возвращает указанный компонент сущности.
command-description-comp-add = Добавляет сущности указанный компонент.
command-description-comp-ensure = Добавляет сущности указанный компонент, если его ещё нет.
command-description-comp-has = Проверяет, есть ли у сущности указанный компонент.

## Операции со скалярами

command-description-AddVecCommand = Прибавляет скаляр к каждому входному элементу.
command-description-SubVecCommand = Вычитает скаляр из каждого входного элемента.
command-description-MulVecCommand = Умножает каждый входной элемент на скаляр.
command-description-DivVecCommand = Делит каждый входной элемент на скаляр.

## Случайные числа и сортировка

command-description-rng-to = Возвращает случайное число от входного значения включительно до заданного аргумента исключительно.
command-description-rng-from = Возвращает случайное число от заданного аргумента включительно до входного значения исключительно.
command-description-rng-prob = Возвращает случайное логическое значение с заданной вероятностью истинного результата от 0 до 1.
command-description-sum = Вычисляет сумму входных значений.
command-description-bin = Подсчитывает, сколько раз встречается каждое уникальное значение во входной последовательности.
command-description-extremes = Поочерёдно берёт элементы с начала и с конца списка.
command-description-sortby = Сортирует элементы по возрастанию вычисленного ключа.
command-description-sortmapby = Сортирует элементы по возрастанию вычисленного ключа и заменяет каждый элемент его ключом.
command-description-sort = Сортирует элементы по возрастанию.
command-description-sortdownby = Сортирует элементы по убыванию вычисленного ключа.
command-description-sortmapdownby = Сортирует элементы по убыванию вычисленного ключа и заменяет каждый элемент его ключом.
command-description-sortdown = Сортирует элементы по убыванию.
command-description-iota = Возвращает список чисел от 1 до N.
command-description-to = Возвращает список чисел от N до M.

## Время и обновление систем

command-description-curtick = Возвращает текущий игровой тик.
command-description-curtime = Возвращает текущее игровое время в формате TimeSpan.
command-description-realtime = Возвращает реальное время с момента запуска в формате TimeSpan.
command-description-servertime = Возвращает текущее игровое время сервера в формате TimeSpan. При вызове на сервере возвращает ноль.
command-description-replace = Заменяет переданные сущности экземплярами заданного прототипа. Сохраняет только положение и угол поворота.
command-description-allcomps = Возвращает все компоненты указанной сущности.
command-description-entitysystemupdateorder-tick = Выводит порядок обновления систем сущностей на каждом тике.
command-description-entitysystemupdateorder-frame = Выводит порядок обновления систем сущностей в каждом кадре.
command-description-more = Показывает содержимое $more — часть результата предыдущей команды, которую Toolshed не вывел.

## Арифметика и побитовые операции

command-description-ModulusCommand = Вычисляет результат операции % для двух значений. Обычно это остаток от деления. Точное поведение зависит от типа данных в C#.
command-description-ModVecCommand = Применяет операцию % к каждому входному значению с указанным постоянным правым операндом.
command-description-BitAndNotCommand = Выполняет побитовое И с инверсией второго операнда.
command-description-bitornot = Выполняет побитовое ИЛИ с инверсией второго операнда.
command-description-BitXnorCommand = Выполняет побитовую эквивалентность (XNOR).
command-description-BitNotCommand = Инвертирует все биты входного значения.
command-description-abs = Возвращает модуль входного значения.
command-description-average = Возвращает среднее арифметическое входных значений.
command-description-bibytecount = Возвращает размер входного значения в байтах для типов, реализующих IBinaryInteger. Результат может отличаться от sizeof.
command-description-shortestbitlength = Возвращает минимальное число бит для представления входного значения.
command-description-countleadzeros = Подсчитывает ведущие нули в двоичной записи входного значения.
command-description-counttrailingzeros = Подсчитывает конечные нули в двоичной записи входного значения.

## Константы с плавающей точкой

command-description-fpi = Число π (3,14159…) типа float.
command-description-fe = Число e (2,71828…) типа float.
command-description-ftau = Число τ (6,28318…) типа float.
command-description-fepsilon = Наименьшее положительное значение типа float (1,4e−45).
command-description-dpi = Число π (3,14159…) типа double.
command-description-de = Число e (2,71828…) типа double.
command-description-dtau = Число τ (6,28318…) типа double.
command-description-depsilon = Наименьшее положительное значение типа double (4,9406564584124654e−324).
command-description-hpi = Число π (3,14…) типа Half.
command-description-he = Число e (2,71…) типа Half.
command-description-htau = Число τ (6,28…) типа Half.
command-description-hepsilon = Наименьшее положительное значение типа Half (5,9604645e−8).

## Округление и представление чисел

command-description-floor = Округляет значение вниз до ближайшего целого.
command-description-ceil = Округляет значение вверх до ближайшего целого.
command-description-round = Округляет входное значение.
command-description-trunc = Отбрасывает дробную часть входного значения.
command-description-round2frac = Округляет значение до указанного числа знаков после запятой.
command-description-exponentbytecount = Возвращает число байт для хранения порядка числа.
command-description-significandbytecount = Возвращает число байт для хранения мантиссы.
command-description-significandbitcount = Возвращает точную длину мантиссы в битах.
command-description-exponentshortestbitcount = Возвращает минимальное число бит для хранения порядка числа.
command-description-stepnext = Переходит к следующему представимому числу с плавающей точкой, прибавляя единицу к мантиссе с учётом переноса.
command-description-stepprev = Переходит к предыдущему представимому числу с плавающей точкой, вычитая единицу из мантиссы с учётом переноса.
command-description-checkedto = Преобразует число в целевой тип. Если преобразование невозможно, выдаёт ошибку.
command-description-saturateto = Преобразует число в целевой тип, ограничивая результат допустимым диапазоном. Например, при преобразовании 382 в byte получится 255 — максимальное значение byte.
command-description-truncto = Преобразует число в целевой тип с усечением. Для целых чисел выполняет побитовое приведение с расширением знака.

## Свойства чисел

command-description-iscanonical = Проверяет, записано ли входное значение в канонической форме.
command-description-iscomplex = Проверяет, является ли само значение комплексным числом независимо от его типа.
command-description-iseven = Проверяет, является ли число чётным. К пакету JavaScript отношения не имеет.
command-description-isodd = Проверяет, является ли число нечётным.
command-description-isfinite = Проверяет, является ли число конечным.
command-description-isimaginary = Проверяет, является ли число чисто мнимым.
command-description-isinfinite = Проверяет, является ли число бесконечностью.
command-description-isinteger = Проверяет, является ли само значение целым числом независимо от его типа.
command-description-isnan = Проверяет, является ли входное значение специальным значением NaN («не число»).
command-description-isnegative = Проверяет, отрицательно ли число.
command-description-ispositive = Проверяет, положительно ли число.
command-description-isreal = Проверяет, является ли число действительным.
command-description-issubnormal = Проверяет, является ли число субнормальным.
command-description-iszero = Проверяет, равно ли значение нулю.

## Степени, корни и тригонометрия

command-description-pow = Возводит левый операнд в степень, заданную правым операндом (x^y).
command-description-sqrt = Вычисляет квадратный корень числа.
command-description-cbrt = Вычисляет кубический корень числа.
command-description-root = Вычисляет корень N-й степени из числа.
command-description-hypot = Вычисляет гипотенузу прямоугольного треугольника с катетами A и B.
command-description-sin = Вычисляет синус числа.
command-description-sinpi = Вычисляет синус произведения входного значения и π.
command-description-asin = Вычисляет арксинус числа.
command-description-asinpi = Вычисляет арксинус входного значения в единицах π.
command-description-cos = Вычисляет косинус числа.
command-description-cospi = Вычисляет косинус произведения входного значения и π.
command-description-acos = Вычисляет арккосинус числа.
command-description-acospi = Вычисляет арккосинус входного значения в единицах π.
command-description-tan = Вычисляет тангенс числа.
command-description-tanpi = Вычисляет тангенс произведения входного значения и π.
command-description-atan = Вычисляет арктангенс числа.
command-description-atanpi = Вычисляет арктангенс входного значения в единицах π.

## Блоки, компоненты и оверлеи

command-description-iterate = Последовательно применяет функцию N раз, передавая результат каждого шага на вход следующего. Возвращает список промежуточных результатов.
command-description-pick = Выбирает случайное значение из входной последовательности.
command-description-tee = Передаёт входные данные указанному блоку, игнорирует его результат и возвращает исходные данные для дальнейшей обработки.
command-description-cmd-info = Возвращает CommandSpec для указанной команды. При отдельном вызове выводит справку по этой команде.
command-description-comp-rm = Удаляет указанный компонент у сущности.
command-description-overlay-toggle = Переключает видимость оверлея.
command-description-overlay-add = Добавляет оверлей, если его ещё нет.
command-description-overlay-remove = Удаляет оверлей.
