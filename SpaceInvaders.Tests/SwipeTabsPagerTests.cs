using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Controls.SwipeTabs;

namespace SpaceInvaders.Tests
{
    // Логика свайпа по вкладкам: блокировка направления, сопротивление у краёв, порог перелистывания
    [TestClass]
    public class SwipeTabsPagerTests
    {
        const float PageWidth = 300f;

        static PagerGestureLogic CreateLogic(int pageCount = 3, int currentIndex = 0, bool enabled = true)
        {
            var logic = new PagerGestureLogic { Enabled = enabled };
            logic.Configure(pageCount, currentIndex, PageWidth);
            return logic;
        }

        [TestMethod]
        public void TryBegin_ReturnsFalseWithoutNeighbours()
        {
            var logic = CreateLogic(pageCount: 1);

            Assert.IsFalse(logic.TryBegin(100, 100), "Одну страницу листать некуда");
        }

        [TestMethod]
        public void TryBegin_ReturnsFalseWhenDisabled()
        {
            var logic = CreateLogic(enabled: false);

            Assert.IsFalse(logic.TryBegin(100, 100), "Выключенный свайп не начинается");
        }

        [TestMethod]
        public void Decide_IgnoresTinyMovement()
        {
            var logic = CreateLogic();
            logic.TryBegin(100, 100);

            var outcome = logic.Decide(104, 103);

            Assert.AreEqual(PagerDragOutcome.Ignore, outcome, "До 10 dp направление не выбираем");
            Assert.IsFalse(logic.IsDragging, "Карусель ещё не едет");
        }

        [TestMethod]
        public void Decide_LocksHorizontalWhenSidewaysDominates()
        {
            var logic = CreateLogic();
            logic.TryBegin(200, 100);

            var outcome = logic.Decide(140, 110);

            Assert.AreEqual(PagerDragOutcome.Horizontal, outcome, "Горизонталь заметно перевесила");
            Assert.IsTrue(logic.IsDragging, "Карусель поехала за пальцем");
        }

        [TestMethod]
        public void Decide_LocksVerticalWhenMostlyUpOrDown()
        {
            var logic = CreateLogic();
            logic.TryBegin(200, 100);

            var outcome = logic.Decide(190, 40);

            Assert.AreEqual(PagerDragOutcome.Vertical, outcome, "Это прокрутка списка, а не свайп");
            Assert.IsFalse(logic.IsDragging);
        }

        [TestMethod]
        public void Decide_RequiresHorizontalToBeatVerticalByRatio()
        {
            var logic = CreateLogic();
            logic.TryBegin(200, 100);

            // 30 по горизонтали против 28 по вертикали: перевес меньше 1.2, значит это диагональная прокрутка
            var outcome = logic.Decide(170, 128);

            Assert.AreEqual(PagerDragOutcome.Vertical, outcome, "Малый перевес не считается свайпом");
        }

        [TestMethod]
        public void DragTo_MovesStripAgainstFinger()
        {
            var logic = CreateLogic(currentIndex: 1);
            logic.TryBegin(200, 100);
            logic.Decide(150, 100);

            Assert.AreEqual(50f, logic.Offset, 0.01f, "Палец влево — лента едет вправо");
        }

        [TestMethod]
        public void DragTo_AddsResistanceOnFirstPage()
        {
            var logic = CreateLogic(currentIndex: 0);
            logic.TryBegin(200, 100);
            logic.Decide(250, 100);

            Assert.AreEqual(-50f * PagerGestureLogic.EdgeResistance, logic.Offset, 0.01f,
                "У первого экрана назад почти не тянется");
        }

        [TestMethod]
        public void Release_FlipsWhenDraggedPastThirdOfWidth()
        {
            var logic = CreateLogic(currentIndex: 0);
            logic.TryBegin(200, 100);
            logic.Decide(150, 100);
            logic.DragTo(90); // сдвиг 110 dp больше трети ширины

            var settle = logic.Release(velocityX: 0f);

            Assert.AreEqual(1, settle.TargetIndex, "Протащили дальше трети — перелистываем");
            Assert.IsTrue(settle.Animated);
            Assert.AreEqual(-PageWidth, settle.TargetOffset, 0.01f);
        }

        [TestMethod]
        public void Release_StaysWhenDraggedLessThanThirdOfWidth()
        {
            var logic = CreateLogic(currentIndex: 0);
            logic.TryBegin(200, 100);
            logic.Decide(180, 100);
            logic.DragTo(170); // сдвиг 30 dp

            var settle = logic.Release(velocityX: 0f);

            Assert.AreEqual(0, settle.TargetIndex, "Без броска и без доли ширины возвращаемся назад");
        }

        [TestMethod]
        public void Release_FlipsOnFastFlick()
        {
            var logic = CreateLogic(currentIndex: 1);
            logic.TryBegin(200, 100);
            logic.Decide(180, 100);

            var settle = logic.Release(velocityX: -900f);

            Assert.AreEqual(2, settle.TargetIndex, "Резкий бросок влево открывает следующую вкладку");
        }

        [TestMethod]
        public void Release_DoesNotFlipOnFlickAgainstDragDirection()
        {
            var logic = CreateLogic(currentIndex: 1);
            logic.TryBegin(200, 100);
            logic.Decide(180, 100);
            logic.DragTo(160);

            var settle = logic.Release(velocityX: 1200f);

            Assert.AreEqual(1, settle.TargetIndex, "Скорость против смещения не перелистывает");
        }

        [TestMethod]
        public void Release_IsNotAnimatedWhenNothingMoved()
        {
            var logic = CreateLogic(currentIndex: 1);

            var settle = logic.Release(velocityX: 0f);

            Assert.AreEqual(1, settle.TargetIndex);
            Assert.IsFalse(settle.Animated, "Двигать некуда — анимация не нужна");
        }

        [TestMethod]
        public void Release_NeverGoesBeforeFirstPage()
        {
            var logic = CreateLogic(currentIndex: 0);
            logic.TryBegin(100, 100);
            logic.Decide(160, 100);
            logic.DragTo(260); // тянем вправо на первом экране

            var settle = logic.Release(velocityX: 1500f);

            Assert.AreEqual(0, settle.TargetIndex, "Левее первой страницы уйти нельзя");
        }

        [TestMethod]
        public void Cancel_ResetsDragging()
        {
            var logic = CreateLogic(currentIndex: 1);
            logic.TryBegin(200, 100);
            logic.Decide(150, 100);

            logic.Cancel();

            Assert.IsFalse(logic.IsDragging);
            Assert.AreEqual(0f, logic.Offset, 0.01f);
        }

        [TestMethod]
        public void SetCurrentIndex_ClampsAndResetsOffset()
        {
            var logic = CreateLogic(currentIndex: 1);
            logic.TryBegin(200, 100);
            logic.Decide(150, 100);

            logic.SetCurrentIndex(10);

            Assert.AreEqual(2, logic.CurrentIndex, "Индекс зажимается последней страницей");
            Assert.AreEqual(0f, logic.Offset, 0.01f);
        }

        [TestMethod]
        public void ComputeSettleDurationMs_ScalesLinearlyWithRemainingDistance()
        {
            Assert.AreEqual(220u, TabPagerHost.ComputeSettleDurationMs(0, 400),
                "При нулевом остатке не опускается ниже минимума 220 мс");
            Assert.AreEqual(435u, TabPagerHost.ComputeSettleDurationMs(200, 400),
                "Половина экрана — ровно середина между 220 и 650 мс");
            Assert.AreEqual(650u, TabPagerHost.ComputeSettleDurationMs(400, 400),
                "Полная ширина страницы — максимальные 650 мс");
            Assert.AreEqual(650u, TabPagerHost.ComputeSettleDurationMs(800, 400),
                "Расстояние больше одной страницы зажимается сверху на 650 мс");
        }
    }
}
