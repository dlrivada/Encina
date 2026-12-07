```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     |  7,249.1 ns |   191.96 ns | 126.97 ns |  1.00 |    0.00 | 0.4425 | 0.1450 |    7808 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 12,237.8 ns |   445.85 ns | 294.90 ns |  1.69 |    0.05 | 0.8545 | 0.2899 |   15360 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 10,619.1 ns |   265.85 ns | 175.84 ns |  1.47 |    0.03 | 0.9003 | 0.2289 |   16048 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     |  7,294.0 ns |   307.86 ns | 183.20 ns |  1.01 |    0.03 | 0.4425 | 0.1526 |    8336 B |        1.07 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    170.0 ns |     1.79 ns |   1.18 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  3,806.6 ns |    47.82 ns |  31.63 ns |  0.53 |    0.01 | 0.1602 |      - |    2712 B |        0.35 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 16,893.8 ns |   368.92 ns | 219.54 ns |  2.33 |    0.05 | 0.4883 |      - |    8592 B |        1.10 |
|                                       |            |                |             |             |             |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           |  7,008.1 ns | 1,776.23 ns |  97.36 ns |  1.00 |    0.00 | 0.4425 | 0.1450 |    7552 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 11,744.6 ns | 2,271.92 ns | 124.53 ns |  1.68 |    0.03 | 0.8545 | 0.2899 |   14336 B |        1.90 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 10,534.7 ns |   336.14 ns |  18.43 ns |  1.50 |    0.02 | 0.9003 | 0.2289 |   15281 B |        2.02 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           |  7,290.4 ns | 2,092.26 ns | 114.68 ns |  1.04 |    0.02 | 0.4425 | 0.1526 |    7568 B |        1.00 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    169.9 ns |    35.24 ns |   1.93 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  3,814.5 ns | 1,144.91 ns |  62.76 ns |  0.54 |    0.01 | 0.1602 |      - |    2712 B |        0.36 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 16,694.4 ns | 3,612.48 ns | 198.01 ns |  2.38 |    0.04 | 0.4883 |      - |    8592 B |        1.14 |
