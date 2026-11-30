```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     | 14,221.1 ns |    669.05 ns |   442.54 ns |  1.00 |    0.00 | 0.0763 | 0.0610 |    8344 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 24,161.8 ns |    926.52 ns |   612.83 ns |  1.70 |    0.07 | 0.1526 | 0.1221 |   16360 B |        1.96 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 23,757.8 ns |    876.46 ns |   579.72 ns |  1.67 |    0.06 | 0.1831 | 0.1526 |   16496 B |        1.98 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     | 15,266.0 ns |    640.85 ns |   423.88 ns |  1.07 |    0.04 | 0.0916 | 0.0763 |    8488 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    667.5 ns |      5.32 ns |     3.52 ns |  0.05 |    0.00 | 0.0010 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  6,554.7 ns |     37.54 ns |    24.83 ns |  0.46 |    0.01 | 0.0305 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 28,904.6 ns |    244.14 ns |   161.48 ns |  2.03 |    0.06 | 0.0916 |      - |    8592 B |        1.03 |
|                                       |            |                |             |             |              |             |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           | 13,914.1 ns |  3,725.06 ns |   204.18 ns |  1.00 |    0.00 | 0.0763 | 0.0610 |    7576 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 24,321.4 ns | 18,589.32 ns | 1,018.94 ns |  1.75 |    0.07 | 0.1526 | 0.1221 |   14568 B |        1.92 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 23,565.3 ns | 12,916.83 ns |   708.01 ns |  1.69 |    0.05 | 0.1831 | 0.1526 |   15472 B |        2.04 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           | 15,275.6 ns | 10,667.58 ns |   584.73 ns |  1.10 |    0.04 | 0.0916 | 0.0610 |    7720 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    675.5 ns |     28.47 ns |     1.56 ns |  0.05 |    0.00 | 0.0010 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  6,744.9 ns |    440.38 ns |    24.14 ns |  0.48 |    0.01 | 0.0305 |      - |    2712 B |        0.36 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 28,548.3 ns |  3,859.56 ns |   211.56 ns |  2.05 |    0.03 | 0.0916 |      - |    8592 B |        1.13 |
