/* Atlas Commerce — product options with their own stock (e.g. a phone's storage + colour).
 *
 * The core script (public.combinationsbehavior.js) works out which values are unavailable, but only
 * adds a "disabled" CSS class: the value can still be picked, and a value picked earlier stays picked
 * when another choice makes it unavailable. This wraps the core behaviour so that an unavailable value
 *   - really is disabled, and
 *   - is cleared if it was selected.
 * It also hides the stock status until every option is chosen: before that the core says "Out of stock",
 * because the stock belongs to the combinations and none is selected yet. For the same reason, adding to
 * the cart too early asks for the missing options here instead of showing the server's "Out of stock".
 * It only runs for products that allow existing attribute combinations only, with the catalog setting
 * AttributeValueOutOfStockDisplayType = Disable. Other products never call createCombinationsBehavior.
 */
(function ($, window) {
    'use strict';

    // Drops the suffix added by the Products.ProductAttributes.PriceAdjustment resource
    function withoutPrice(text) {
        return (text || '').replace(/\s*\[[+-][^\]]*\]\s*$/, '');
    }

    function showSelectedNames($form) {
        // A swatch has no visible text, so show the chosen value's name next to the prompt ("Colour: Blue")
        $('.color-squares[data-attr]', $form).each(function () {
            var $list = $(this);
            var $prompt = $list.closest('dd').prev('dt').find('.text-prompt');
            var $name = $prompt.siblings('.atlas-option-selected');
            if (!$name.length) $name = $('<span class="atlas-option-selected" aria-live="polite"></span>').insertAfter($prompt);

            var $selected = $list.find('input:checked').closest('li');
            $name.text($selected.find('.attribute-square-container').attr('title') || '');
        });
    }

    // Required options with nothing chosen yet
    function getMissingLists($form) {
        return $('[data-attr]', $form).filter(function () {
            return $(this).closest('dd').prev('dt').find('.required').length > 0 && $(this).find('[data-attr-value]').filter(function () {
                return $(this).is(':selected') || $('input', this).is(':checked');
            }).length === 0;
        });
    }

    function toggleStockStatus($form) {
        var anyAvailable = $('[data-attr] [data-attr-value]:not(.disabled)', $form).length > 0; // none: it really is sold out
        $form.toggleClass('atlas-stock-pending', anyAvailable && getMissingLists($form).length > 0);
    }

    function askForMissingOptions() {
        var add = window.AjaxCart && AjaxCart.addproducttocart_details;
        if (!add) return;
        AjaxCart.addproducttocart_details = function (url, formSelector) {
            var $form = $(formSelector);
            if (!$form.hasClass('atlas-stock-pending')) return add.call(this, url, formSelector);

            AjaxCart.buyNowPending = false; // set by AtlasCommerce.buyNow just before this call
            AjaxCart.buyNowRedirectUrl = null;
            var $missing = getMissingLists($form);
            var messages = $missing.map(function () {
                var prompt = $(this).closest('dd').prev('dt').find('.text-prompt').text().trim();
                return $form.data('select-option-text').replace('{0}', prompt);
            }).get();
            displayBarNotification(messages, 'error', 3500);
            $missing.first().closest('dd')[0].scrollIntoView({ block: 'center', behavior: 'smooth' });
        };
    }

    function enhance(behavior) {
        var $form = $(behavior.settings.contentEl).filter('form');
        var toggle = behavior.toggleAttributeValue;
        var process = behavior.processCombinations;
        var cleared = false;

        $form.addClass('atlas-stock-options');
        toggleStockStatus($form);
        // "128GB [+GH₵300.00]" -> "128GB": the product price already changes with the choice.
        // Checkboxes keep theirs: those are paid extras.
        $('.option-list[data-attr] input:radio + label', $form).text(function (i, text) { return withoutPrice(text); });
        $('.color-squares .attribute-square-container', $form).attr('title', function (i, title) { return withoutPrice(title); });
        $('.color-squares li', $form).each(function () {
            $('input', this).attr('aria-label', $('.attribute-square-container', this).attr('title'));
        });

        behavior.toggleAttributeValue = function (valueId, enabled) {
            toggle.call(this, valueId, enabled);

            var $value = $('[data-attr-value=' + valueId + ']', $form);
            var $inputs = $value.find('input:radio, input:checkbox');
            if (!enabled && ($value.is(':selected') || $inputs.is(':checked'))) {
                this.unselectValues([valueId]);
                cleared = true;
            }
            $value.filter('option').add($inputs).prop('disabled', !enabled);
        };

        behavior.processCombinations = function () {
            cleared = false;
            process.call(this);
            // The core reads the selection once per pass, so with three or more options a value
            // cleared in this pass can still affect the ones after it: go over them again.
            if (cleared && this.params.availableAttributeIds.length > 2) process.call(this);
            showSelectedNames($form);
            toggleStockStatus($form);
        };

        return behavior;
    }

    // Registered before the inline scripts in _ProductAttributes, so it runs before they call the function
    $(function () {
        var create = window.createCombinationsBehavior;
        if (typeof create !== 'function') return;
        window.createCombinationsBehavior = function (settings) { return enhance(create(settings)); };
        askForMissingOptions();
    });
})(jQuery, window);
