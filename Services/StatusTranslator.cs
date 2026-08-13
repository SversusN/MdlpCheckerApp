namespace MdlpCheckerApp.Services;

public static class StatusTranslator
{
    private static readonly Dictionary<string, string> StatusMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["marked"] = "Ожидает выпуска",
        ["lp_sampled"] = "Отобран образец",
        ["moved_for_disposal"] = "Передан на уничтожение",
        ["disposed"] = "Уничтожен",
        ["out_of_circulation"] = "Выведен из оборота",
        ["transfered_to_owner"] = "Ожидает подтверждения получения собственником",
        ["shipped"] = "Отгружен в РФ",
        ["arrived"] = "Ввезен на территорию РФ",
        ["declared"] = "Задекларирован",
        ["in_circulation"] = "В обороте",
        ["in_realization"] = "Отгружен",
        ["paused_circulation"] = "Оборот приостановлен",
        ["in_sale"] = "Продан в розницу",
        ["in_discount_prescription_sale"] = "Отпущен по льготному рецепту",
        ["in_medical_use"] = "Выдан для медицинского применения",
        ["relabeled"] = "Перемаркирован",
        ["reexported"] = "Реэкспорт",
        ["released_contract"] = "Ожидает передачи собственнику",
        ["moved_to_unregistered"] = "Отгружен на незарегистрированное место деятельности",
        ["expired"] = "Срок годности истек",
        ["change_owner"] = "Ожидает подтверждения смены собственника",
        ["change_owner_state_gov"] = "Ожидает подтверждения получения новым владельцем",
        ["confirm_return_paused"] = "Ожидает подтверждения возврата приостановленных лекарственных препаратов",
        ["experiment_outbound"] = "Выведен из оборота (накопленный в рамках эксперимента)",
        ["in_partial_medical_use"] = "Частично выдан для медицинского применения",
        ["in_partial_sale"] = "Частично продан в розницу",
        ["in_partial_discount_prescription_sale"] = "Частично отпущен по льготному рецепту",
        ["in_partial_dispensing_by_document"] = "Частично выдан по документам",
        ["moved_to_eeu"] = "Отгружен в ЕАЭС",
        ["moved_to_warehouse"] = "Принят на склад из ЗТК",
        ["emission"] = "Эмитирован",
        ["ofd_retail_error"] = "Продан в розницу с отклонением от требований в части выбытия ЛП",
        ["ofd_discount_prescription_error"] = "Отпущен по льготному рецепту (ККТ) с отклонением от требований в части выбытия ЛП",
        ["transferred_for_release"] = "Ожидает подтверждения получения собственником до ввода в оборот",
        ["waiting_for_release"] = "Ожидает ввода в оборот собственником",
        ["emitted"] = "Эмитирован",
        ["marked_not_paid"] = "Ожидает выпуска, не оплачен",
        ["expired_not_paid"] = "Истек срок ожидания оплаты",
        ["emitted_paid"] = "Эмитирован, готов к использованию",
        ["discount_prescription_error"] = "Отпущен по льготному рецепту с отклонением от требований в части выбытия ЛП",
        ["med_care_error"] = "Отпущен для медицинского применения с отклонением от требований в части выбытия ЛП",
        ["declared_warehouse"] = "Принят на склад из ЗТК",
        ["transferred_to_customs"] = "Передан для маркировки в ЗТК",
        ["transferred_to_importer"] = "Ожидает подтверждения импортером",
        ["in_arbitration"] = "В арбитраже",
        ["waiting_confirmation"] = "Ожидает подтверждения",
        ["transfer_to_production"] = "Ожидает подтверждения возврата",
        ["waiting_change_property"] = "Ожидает подтверждения корректировки",
        ["eliminated"] = "Не использован",
        ["transferred_to_agent"] = "Отгружен по агентскому договору",
        ["awaiting_return_confirmation"] = "Ожидает подтверждения возврата иностранного ЛП",
        ["dispensing_by_document"] = "Выдан по документам",
        ["ooc_part_sale"] = "Частичная продажа, остаток списан",
        ["ooc_part_prescription_sale"] = "Частичный отпуск по ЛР, остаток списан",
        ["ooc_part_medical_use"] = "Частичное медицинское применение, остаток списан",
        ["ooc_part_dispensing_by_doc"] = "Частично выдан по документам, остаток списан",
        ["in_partial_ooc"] = "Частично выведен из оборота",
        // --- Общие / нефарма / Честный ЗНАК ---
        ["item_sold_receipt"] = "Продан по чеку",
        ["item_sold"] = "Продан",
        ["item_in_circulation"] = "В обороте",
        ["item_not_in_circulation"] = "Не в обороте",
        ["item_emitted"] = "Эмитирован",
        ["item_released"] = "Выпущен",
        ["item_arrived"] = "Ввезён",
        ["item_shipped"] = "Отгружен",
        ["item_moved"] = "Перемещён",
        ["item_disposed"] = "Утилизирован",
        ["item_destroyed"] = "Уничтожен",
        ["item_returned"] = "Возвращён",
        ["RETIRED"] = "Выбыл / Выведен из оборота",
        ["INTRODUCED"] = "Введён в оборот",
        ["EMITTED"] = "Эмитирован",
        ["MARKED"] = "Маркирован",
        ["SOLD"] = "Продан",
        ["WRITTEN_OFF"] = "Списан",
        ["AGGREGATED"] = "В составе агрегата",
        ["DISAGGREGATED"] = "Расагрегирован"
    };

    public static string Translate(string statusCode, int? emissionType = null)
    {
        if (string.IsNullOrWhiteSpace(statusCode))
            return "";

        if (string.Equals(statusCode, "released_foreign", StringComparison.OrdinalIgnoreCase))
        {
            return emissionType switch
            {
                3 => "Ожидает отгрузки в РФ",
                4 => "Маркирован в ЗТК",
                _ => "Ожидает отгрузки в РФ / Маркирован в ЗТК (тип эмиссии неизвестен)"
            };
        }

        if (string.Equals(statusCode, "released_foreign_not_paid", StringComparison.OrdinalIgnoreCase))
        {
            return emissionType switch
            {
                3 => "Ожидает отгрузки в РФ, не оплачен",
                4 => "Маркирован в ЗТК, не оплачен",
                _ => "Ожидает отгрузки в РФ / Маркирован в ЗТК, не оплачен"
            };
        }

        if (StatusMap.TryGetValue(statusCode, out var translated))
            return translated;

        return statusCode;
    }
}
