document.addEventListener('DOMContentLoaded', () => {
    const fromInput = document.getElementById('fromStation');
    const toInput = document.getElementById('toStation');
    const swapButton = document.getElementById('swapBtn');
    const form = document.getElementById('trainSearchForm');
    const feedback = document.getElementById('formFeedback');

    if (fromInput && toInput && swapButton) {
        swapButton.addEventListener('click', () => {
            [fromInput.value, toInput.value] = [toInput.value, fromInput.value];
        });
    }

    const dateInput = document.getElementById('journeyDate');
    const hiddenDateInput = document.getElementById('hiddenDate');
    const calendarPopup = document.getElementById('calendarPopup');
    const calendarGrid = document.getElementById('calendarGrid');
    const monthYearDisplay = document.getElementById('monthYearDisplay');
    const previousMonthButton = document.getElementById('prevMonth');
    const nextMonthButton = document.getElementById('nextMonth');

    if (dateInput && hiddenDateInput && calendarPopup && calendarGrid && monthYearDisplay &&
        previousMonthButton && nextMonthButton) {
        let visibleMonth = new Date();
        visibleMonth.setDate(1);
        const monthNames = ['January', 'February', 'March', 'April', 'May', 'June',
            'July', 'August', 'September', 'October', 'November', 'December'];

        const renderCalendar = () => {
            const year = visibleMonth.getFullYear();
            const month = visibleMonth.getMonth();
            const firstWeekday = (new Date(year, month, 1).getDay() + 6) % 7;
            const daysInMonth = new Date(year, month + 1, 0).getDate();
            const today = new Date();
            today.setHours(0, 0, 0, 0);

            monthYearDisplay.textContent = `${monthNames[month]} ${year}`;
            calendarGrid.replaceChildren();

            for (let index = 0; index < firstWeekday; index++) {
                calendarGrid.appendChild(document.createElement('div'));
            }

            for (let day = 1; day <= daysInMonth; day++) {
                const date = new Date(year, month, day);
                const dayButton = document.createElement('button');
                dayButton.type = 'button';
                dayButton.className = 'calendar-day';
                dayButton.textContent = String(day);
                dayButton.disabled = date < today;

                const value = `${year}-${String(month + 1).padStart(2, '0')}-${String(day).padStart(2, '0')}`;
                if (value === hiddenDateInput.value) {
                    dayButton.classList.add('selected');
                }

                dayButton.addEventListener('click', () => {
                    hiddenDateInput.value = value;
                    dateInput.value = `${String(day).padStart(2, '0')} ${monthNames[month].slice(0, 3)}, ${year}`;
                    calendarPopup.style.display = 'none';
                    renderCalendar();
                });
                calendarGrid.appendChild(dayButton);
            }
        };

        dateInput.addEventListener('click', () => {
            const showCalendar = calendarPopup.style.display !== 'block';
            calendarPopup.style.display = showCalendar ? 'block' : 'none';
            if (showCalendar) {
                renderCalendar();
            }
        });

        previousMonthButton.addEventListener('click', () => {
            visibleMonth.setMonth(visibleMonth.getMonth() - 1);
            renderCalendar();
        });
        nextMonthButton.addEventListener('click', () => {
            visibleMonth.setMonth(visibleMonth.getMonth() + 1);
            renderCalendar();
        });
        document.addEventListener('click', event => {
            if (!dateInput.contains(event.target) && !calendarPopup.contains(event.target)) {
                calendarPopup.style.display = 'none';
            }
        });
    }

    if (form && feedback && fromInput && toInput && hiddenDateInput) {
        form.addEventListener('submit', event => {
            feedback.textContent = '';
            if (!fromInput.value.trim() || !toInput.value.trim() || !hiddenDateInput.value) {
                event.preventDefault();
                feedback.textContent = 'Please select source, destination, and journey date.';
                return;
            }
            if (fromInput.value.trim() === toInput.value.trim()) {
                event.preventDefault();
                feedback.textContent = 'Source and destination stations cannot be the same.';
            }
        });
    }
});
