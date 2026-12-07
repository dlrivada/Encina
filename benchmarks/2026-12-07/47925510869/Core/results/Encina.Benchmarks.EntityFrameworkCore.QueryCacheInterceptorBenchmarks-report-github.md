```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     |  7,982.3 ns |    475.53 ns | 282.98 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 13,615.3 ns |    413.24 ns | 245.91 ns |  1.71 |    0.06 | 0.8545 | 0.2899 |   15360 B |        1.88 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 11,696.9 ns |    338.52 ns | 177.05 ns |  1.47 |    0.05 | 0.9003 | 0.2289 |   16048 B |        1.96 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     |  8,104.9 ns |    390.13 ns | 232.16 ns |  1.02 |    0.04 | 0.4425 | 0.1526 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    175.7 ns |      1.48 ns |   0.88 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  4,004.6 ns |     99.15 ns |  65.58 ns |  0.50 |    0.02 | 0.1602 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 17,423.8 ns |    177.20 ns | 105.45 ns |  2.19 |    0.07 | 0.4883 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |              |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           |  7,790.0 ns |  5,724.47 ns | 313.78 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 13,381.6 ns | 14,289.15 ns | 783.24 ns |  1.72 |    0.11 | 0.8545 | 0.2899 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 11,823.8 ns |  4,476.29 ns | 245.36 ns |  1.52 |    0.06 | 0.9003 | 0.2289 |   15280 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           |  8,301.2 ns |  1,412.91 ns |  77.45 ns |  1.07 |    0.04 | 0.4425 | 0.1526 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    176.6 ns |     84.82 ns |   4.65 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  3,961.5 ns |  1,088.38 ns |  59.66 ns |  0.51 |    0.02 | 0.1602 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 17,239.8 ns |  1,700.26 ns |  93.20 ns |  2.22 |    0.08 | 0.4883 |      - |    8592 B |        1.16 |
