import { LabelPipe } from './label.pipe';

describe('LabelPipe', () => {
  const pipe = new LabelPipe();

  it('splits PascalCase into words', () => {
    expect(pipe.transform('InProgress')).toBe('In progress');
  });

  it('keeps single words', () => {
    expect(pipe.transform('Open')).toBe('Open');
  });

  it('handles empty values', () => {
    expect(pipe.transform(null)).toBe('');
  });
});
