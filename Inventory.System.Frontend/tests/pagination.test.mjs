import assert from 'node:assert/strict'
import test from 'node:test'
import { isPastLastPage, tableChangeToFilters } from '../src/shared/utils/pagination.ts'

const page = (items, number) => ({ items, page: number, pageSize: 10, total: 0 })

test('an empty page after the first one is past the last page', () => {
  assert.equal(isPastLastPage(page([], 3)), true)
  assert.equal(isPastLastPage(page([], 1)), false)
  assert.equal(isPastLastPage(page([{ id: 1 }], 3)), false)
})

test('changing the page keeps the order', () => {
  const sorter = { columnKey: 'UnitPrice', order: 'descend' }
  assert.deepEqual(tableChangeToFilters({ current: 2 }, sorter, { action: 'paginate' }),
    { page: 2, orderBy: 'UnitPrice', orderDirection: 'Descending' })
})

test('sorting goes back to the first page', () => {
  const sorter = { columnKey: 'Name', order: 'ascend' }
  assert.deepEqual(tableChangeToFilters({ current: 4 }, sorter, { action: 'sort' }),
    { page: 1, orderBy: 'Name', orderDirection: 'Ascending' })
})

test('clearing the sort removes the order', () => {
  const sorter = { columnKey: 'Name', order: undefined }
  assert.deepEqual(tableChangeToFilters({ current: 1 }, sorter, { action: 'sort' }),
    { page: 1, orderBy: undefined, orderDirection: undefined })
})
