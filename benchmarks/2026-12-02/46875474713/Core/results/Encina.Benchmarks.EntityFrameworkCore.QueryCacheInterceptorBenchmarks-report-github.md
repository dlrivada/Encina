```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     | 14,185.8 ns |   470.39 ns | 279.92 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 23,136.2 ns |   489.04 ns | 323.47 ns |  1.63 |    0.04 | 0.8545 | 0.2747 |   16128 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 27,869.0 ns |   394.37 ns | 260.85 ns |  1.97 |    0.04 | 0.8850 | 0.2136 |   16305 B |        1.99 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     | 14,545.9 ns |   470.33 ns | 311.09 ns |  1.03 |    0.03 | 0.4425 | 0.1526 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    281.2 ns |     2.09 ns |   1.38 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  7,193.0 ns |    17.25 ns |  10.27 ns |  0.51 |    0.01 | 0.1602 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 30,940.5 ns |   130.06 ns |  68.03 ns |  2.18 |    0.04 | 0.4883 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |             |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           | 14,739.9 ns | 3,451.16 ns | 189.17 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 22,854.1 ns | 8,237.36 ns | 451.52 ns |  1.55 |    0.03 | 0.8545 | 0.2747 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 25,724.5 ns | 6,805.62 ns | 373.04 ns |  1.75 |    0.03 | 0.8850 | 0.2136 |   15281 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           | 14,543.4 ns | 5,049.70 ns | 276.79 ns |  0.99 |    0.02 | 0.4425 | 0.1526 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    279.1 ns |    38.12 ns |   2.09 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  7,101.5 ns |   782.38 ns |  42.88 ns |  0.48 |    0.01 | 0.1602 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 30,716.2 ns |   723.71 ns |  39.67 ns |  2.08 |    0.02 | 0.4883 |      - |    8592 B |        1.16 |
