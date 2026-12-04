import { toParams } from './api.service';

describe('toParams', () => {
  it('drops empty, false and undefined values', () => {
    const params = toParams({
      search: '',
      status: 'Open',
      mine: false,
      page: 2,
      priority: undefined,
    });
    expect(params.toString()).toBe('status=Open&page=2');
  });

  it('keeps true booleans', () => {
    expect(toParams({ mine: true }).toString()).toBe('mine=true');
  });
});
