// Please see documentation at https://docs.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

//function chargerProduits(type) {
//    $.ajax({
//        url: 'Home/AfficherPrduits',
//        type: 'POST',
//        data: { "TypeProduit": type },
//        success: function (data) {
//            div("#divListeProduits").html(data);
//        }
//    });
//}

function chargerProduits(type) {
    $("#divListeProduits").load('Home/AfficherPrduits', { "TypeProduit": type });
}