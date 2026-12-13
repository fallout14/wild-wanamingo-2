# Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Resources/Locale/en-US/_Misfits/ticket-system.ftl
# Changed for Wild Wanamingo: AHelp tickets only; mentor help, toasts and chat history strings left out.

ticket-system-claim-button = Claim
ticket-system-unclaim-button = Unclaim
ticket-system-resolve-button = Resolve
ticket-system-reopen-button = Reopen
ticket-system-no-ticket = No ticket for this player this round.
ticket-system-status-open = [color=#ef4444]Ticket #{$id}: open, unclaimed[/color]
ticket-system-status-claimed = [color=#eab308]Ticket #{$id}: claimed by {$admin}[/color]
ticket-system-status-resolved = [color=#22c55e]Ticket #{$id}: resolved by {$admin}[/color]
ticket-system-resolver-system = System
ticket-system-created = [{$type} TICKET #{$id}] {$player} opened a new ticket.
ticket-system-resolved-with-cooldown = Your ticket has been resolved. If you need more help, please wait a minute before opening a new one.
ticket-system-cooldown-blocked = Please wait a minute after your last ticket was resolved before opening a new one.
ticket-system-reminder-ahelp = [AHELP TICKET] {$count} unclaimed ticket(s) waiting. Claim them in the AHelp panel.

ticket-audit-log-button = Audit Log
ticket-audit-log-window-title = Help Ticket Audit Log

ticket-audit-filter-player-label = Player (name or ID):
ticket-audit-filter-player-placeholder = Enter a name or GUID...
ticket-audit-filter-admin-label = Admin name:
ticket-audit-filter-admin-placeholder = Search by admin name...
ticket-audit-filter-date-from = From date:
ticket-audit-filter-date-to = To date:
ticket-audit-filter-date-placeholder = YYYY-MM-DD
ticket-audit-filter-search = Search
ticket-audit-filter-clear = Clear filters
ticket-audit-filter-month-this = This month
ticket-audit-filter-month-last = Last month
ticket-audit-filter-month-two-ago = Two months ago

ticket-audit-tab-events = Audit events
ticket-audit-tab-stats = Admin statistics

ticket-audit-header-time = Time
ticket-audit-header-id = Ticket
ticket-audit-header-event = Event
ticket-audit-header-player = Player
ticket-audit-header-admin = Admin

ticket-audit-pagination-prev = ← Prev
ticket-audit-pagination-next = Next →
ticket-audit-pagination-label = Page {$page} of {$total} ({$count} events)
ticket-audit-pagination-placeholder = Loading...

ticket-audit-stats-label = Ticket handling per admin, for the selected period
ticket-audit-stats-admin = Admin
ticket-audit-stats-resolved = Resolved
ticket-audit-stats-claimed = Claimed
ticket-audit-stats-ratio = Share
ticket-audit-stats-empty = No statistics for the selected period.
ticket-audit-stats-summary-ahelp = {$created} tickets opened, {$answered} answered ({$pct})

ticket-audit-log-empty = No ticket events found.

ticket-audit-event-created = Created
ticket-audit-event-claimed = Claimed
ticket-audit-event-unclaimed = Unclaimed
ticket-audit-event-resolved = Resolved
ticket-audit-event-reopened = Reopened
ticket-audit-event-auto-resolved = Auto-resolved
