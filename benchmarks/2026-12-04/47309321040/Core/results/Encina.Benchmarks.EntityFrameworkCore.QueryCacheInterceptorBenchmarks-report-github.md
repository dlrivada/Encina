```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.29GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.41 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     |  7,761.2 ns |   467.96 ns | 309.53 ns |  1.00 |    0.00 | 0.4425 | 0.1450 |    7808 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 12,278.0 ns |   822.00 ns | 543.70 ns |  1.58 |    0.09 | 0.8545 | 0.2899 |   15360 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 10,690.8 ns |   599.21 ns | 396.34 ns |  1.38 |    0.07 | 0.9003 | 0.2289 |   16048 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     |  7,302.1 ns |   222.18 ns | 146.96 ns |  0.94 |    0.04 | 0.4425 | 0.1526 |    8336 B |        1.07 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    173.6 ns |     3.65 ns |   1.91 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  3,860.3 ns |    60.82 ns |  40.23 ns |  0.50 |    0.02 | 0.1602 |      - |    2712 B |        0.35 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 17,093.2 ns |   392.49 ns | 259.61 ns |  2.21 |    0.09 | 0.4883 |      - |    8592 B |        1.10 |
|                                       |            |                |             |             |             |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           |  7,416.8 ns | 3,380.59 ns | 185.30 ns |  1.00 |    0.00 | 0.4425 | 0.1450 |    7552 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 13,097.5 ns | 9,526.80 ns | 522.20 ns |  1.77 |    0.07 | 0.8545 | 0.2899 |   14336 B |        1.90 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 11,161.8 ns | 8,162.59 ns | 447.42 ns |  1.51 |    0.06 | 0.9003 | 0.2289 |   15280 B |        2.02 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           |  8,061.3 ns | 4,163.97 ns | 228.24 ns |  1.09 |    0.04 | 0.4425 | 0.1526 |    7568 B |        1.00 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    179.1 ns |    66.31 ns |   3.63 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  4,030.6 ns | 1,306.37 ns |  71.61 ns |  0.54 |    0.01 | 0.1602 |      - |    2712 B |        0.36 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 17,036.6 ns | 2,279.27 ns | 124.93 ns |  2.30 |    0.05 | 0.4883 |      - |    8592 B |        1.14 |
