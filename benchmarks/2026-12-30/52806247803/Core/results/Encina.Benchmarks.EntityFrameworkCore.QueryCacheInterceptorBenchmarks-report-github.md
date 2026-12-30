```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     |  7,746.3 ns |    571.66 ns |   378.12 ns |  1.00 |    0.00 | 0.4425 | 0.1450 |    7808 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 13,236.5 ns |    706.22 ns |   420.26 ns |  1.71 |    0.09 | 0.8545 | 0.2899 |   15360 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 11,373.6 ns |    665.68 ns |   440.31 ns |  1.47 |    0.09 | 0.9003 | 0.2289 |   16048 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     |  8,626.2 ns |    844.89 ns |   558.84 ns |  1.12 |    0.09 | 0.4425 | 0.1526 |    8336 B |        1.07 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    179.0 ns |      2.20 ns |     1.31 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  3,984.9 ns |     56.08 ns |    37.09 ns |  0.52 |    0.02 | 0.1602 |      - |    2712 B |        0.35 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 17,687.6 ns |    263.56 ns |   156.84 ns |  2.29 |    0.11 | 0.4883 |      - |    8592 B |        1.10 |
|                                       |            |                |             |             |              |             |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           |  8,727.8 ns | 13,278.22 ns |   727.82 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 14,209.9 ns | 19,003.65 ns | 1,041.65 ns |  1.64 |    0.16 | 0.8545 | 0.2899 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 12,202.0 ns |  6,445.36 ns |   353.29 ns |  1.40 |    0.11 | 0.9003 | 0.2289 |   15280 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           |  8,824.2 ns |  8,982.47 ns |   492.36 ns |  1.02 |    0.09 | 0.4425 | 0.1526 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    182.7 ns |    105.03 ns |     5.76 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  4,021.5 ns |    734.71 ns |    40.27 ns |  0.46 |    0.04 | 0.1602 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 17,948.4 ns |  4,515.29 ns |   247.50 ns |  2.07 |    0.16 | 0.4883 |      - |    8592 B |        1.16 |
