# RC40.3 – Dynamic Hospital Department Refresh

## Fix
- The hospital selector in the daily visit statistics Create form now refreshes departments immediately.
- Only active departments belonging to the selected hospital are returned.
- Department ordering follows `SortOrder`, then title, then id.
- Previous department inputs are removed after hospital change to prevent cross-hospital statistics.
- Daily total is reset and recalculated automatically.
- A loading state, active department count, empty-state message, and request error state are included.
- Edit keeps its hospital locked and preserves the existing behavior.

## Database
No database changes are required.
