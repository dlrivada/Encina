```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     |  9,133.3 ns | 1,325.84 ns |   876.96 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 15,654.1 ns | 2,342.88 ns | 1,549.67 ns |  1.73 |    0.22 | 0.8545 | 0.2899 |   15360 B |        1.88 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 12,894.5 ns |   553.46 ns |   329.36 ns |  1.42 |    0.13 | 0.9003 | 0.2289 |   16048 B |        1.96 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     |  8,546.9 ns |   510.38 ns |   303.72 ns |  0.94 |    0.09 | 0.4425 | 0.1526 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    182.7 ns |     4.48 ns |     2.96 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  4,084.2 ns |   121.23 ns |    72.14 ns |  0.45 |    0.04 | 0.1602 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 17,961.4 ns |   193.48 ns |   127.98 ns |  1.98 |    0.17 | 0.4883 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |             |             |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           |  8,094.8 ns | 5,644.17 ns |   309.38 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 12,433.7 ns | 3,930.36 ns |   215.44 ns |  1.54 |    0.06 | 0.8545 | 0.2899 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 11,004.6 ns |   641.14 ns |    35.14 ns |  1.36 |    0.05 | 0.9003 | 0.2289 |   15280 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           |  7,842.9 ns | 2,483.75 ns |   136.14 ns |  0.97 |    0.04 | 0.4425 | 0.1526 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    179.7 ns |    12.09 ns |     0.66 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  4,085.3 ns | 2,206.15 ns |   120.93 ns |  0.51 |    0.02 | 0.1602 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 18,068.1 ns | 2,879.67 ns |   157.84 ns |  2.23 |    0.08 | 0.4883 |      - |    8592 B |        1.16 |
