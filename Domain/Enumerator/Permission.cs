using System.Text.Json.Serialization;
using Domain.Util;

namespace Domain.Enumerator;

[JsonConverter(typeof(JsonStringEnumConverter<Permission>))]
public enum Permission
{
    [EnumDescription("ORDERS_VIEW")]
    ORDERS_VIEW = 1,

    [EnumDescription("ORDERS_EDIT")]
    ORDERS_EDIT = 2,

    [EnumDescription("PRODUCTION_VIEW")]
    PRODUCTION_VIEW = 3,

    [EnumDescription("PRODUCTION_EDIT")]
    PRODUCTION_EDIT = 4,

    [EnumDescription("PRODUCTS_VIEW")]
    PRODUCTS_VIEW = 5,

    [EnumDescription("PRODUCTS_EDIT")]
    PRODUCTS_EDIT = 6,

    [EnumDescription("PURCHASES_VIEW")]
    PURCHASES_VIEW = 7,

    [EnumDescription("PURCHASES_EDIT")]
    PURCHASES_EDIT = 8,

    [EnumDescription("FINANCE_VIEW")]
    FINANCE_VIEW = 9,

    [EnumDescription("FINANCE_EDIT")]
    FINANCE_EDIT = 10,

    [EnumDescription("REPORTS_VIEW")]
    REPORTS_VIEW = 11,

    [EnumDescription("REPORTS_EDIT")]
    REPORTS_EDIT = 12,

    [EnumDescription("SETTINGS_COMPANY")]
    SETTINGS_COMPANY = 13,

    [EnumDescription("SETTINGS_WOOD")]
    SETTINGS_WOOD = 14,

    [EnumDescription("SETTINGS_COSTS")]
    SETTINGS_COSTS = 15,

    [EnumDescription("SETTINGS_EXPENSES")]
    SETTINGS_EXPENSES = 16,

    [EnumDescription("SETTINGS_USERS")]
    SETTINGS_USERS = 17,

    [EnumDescription("SETTINGS_CHANNELS")]
    SETTINGS_CHANNELS = 18,

    [EnumDescription("SETTINGS_DATA")]
    SETTINGS_DATA = 19
}
