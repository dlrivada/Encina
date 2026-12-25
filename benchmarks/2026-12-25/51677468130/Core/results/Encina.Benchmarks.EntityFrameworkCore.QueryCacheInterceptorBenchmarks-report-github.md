```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.38GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.72 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                                | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------ |------------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     | 3           | 11,743.2 ns | 612.90 ns | 405.40 ns |  1.00 |    0.00 | 0.0763 | 0.0610 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 3           | 19,514.6 ns | 291.96 ns | 193.11 ns |  1.66 |    0.06 | 0.1526 | 0.1221 |   16128 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 3           | 17,992.1 ns | 808.12 ns | 534.52 ns |  1.53 |    0.07 | 0.1526 | 0.1221 |   16304 B |        1.99 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     | 3           | 11,278.2 ns | 591.70 ns | 391.37 ns |  0.96 |    0.04 | 0.0763 | 0.0610 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     | 3           |    220.9 ns |   0.71 ns |   0.42 ns |  0.02 |    0.00 | 0.0014 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     | 3           |  5,443.1 ns |  12.06 ns |   7.18 ns |  0.46 |    0.02 | 0.0305 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 3           | 23,720.1 ns | 115.71 ns |  68.86 ns |  2.02 |    0.07 | 0.0916 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |             |           |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | MediumRun  | 15             | 2           | 10          | 11,298.7 ns | 351.70 ns | 515.52 ns |  1.00 |    0.00 | 0.0763 | 0.0610 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | MediumRun  | 15             | 2           | 10          | 20,410.0 ns | 348.98 ns | 522.34 ns |  1.81 |    0.10 | 0.1526 | 0.1221 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | MediumRun  | 15             | 2           | 10          | 17,929.0 ns | 474.15 ns | 695.00 ns |  1.59 |    0.10 | 0.1526 | 0.1221 |   15280 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | MediumRun  | 15             | 2           | 10          | 11,498.7 ns | 297.87 ns | 445.84 ns |  1.02 |    0.06 | 0.0763 | 0.0610 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | MediumRun  | 15             | 2           | 10          |    223.5 ns |   0.67 ns |   0.94 ns |  0.02 |    0.00 | 0.0014 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | MediumRun  | 15             | 2           | 10          |  5,446.5 ns |  29.93 ns |  43.87 ns |  0.48 |    0.02 | 0.0305 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | MediumRun  | 15             | 2           | 10          | 23,295.3 ns | 111.15 ns | 159.41 ns |  2.07 |    0.10 | 0.0916 |      - |    8592 B |        1.16 |
