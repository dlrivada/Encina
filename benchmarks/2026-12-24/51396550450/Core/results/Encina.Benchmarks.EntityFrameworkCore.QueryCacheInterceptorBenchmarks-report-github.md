```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     |  9,864.4 ns |    216.97 ns | 129.11 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 16,985.4 ns |    574.21 ns | 341.70 ns |  1.72 |    0.04 | 0.8545 | 0.2747 |   16128 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 15,648.2 ns |    367.69 ns | 243.20 ns |  1.59 |    0.03 | 0.8850 | 0.2136 |   16305 B |        1.99 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     | 10,340.6 ns |    266.83 ns | 176.49 ns |  1.05 |    0.02 | 0.4425 | 0.1526 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    210.9 ns |      0.72 ns |   0.47 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  5,435.2 ns |     18.71 ns |  11.13 ns |  0.55 |    0.01 | 0.1602 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 24,376.4 ns |    120.92 ns |  79.98 ns |  2.47 |    0.03 | 0.4883 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |              |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           | 10,175.6 ns |  3,531.98 ns | 193.60 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 17,124.9 ns | 10,113.38 ns | 554.35 ns |  1.68 |    0.05 | 0.8545 | 0.2747 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 15,665.2 ns |  5,627.52 ns | 308.46 ns |  1.54 |    0.04 | 0.8850 | 0.2136 |   15281 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           | 10,475.2 ns |  2,328.86 ns | 127.65 ns |  1.03 |    0.02 | 0.4425 | 0.1526 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    209.3 ns |      8.05 ns |   0.44 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  5,503.0 ns |  1,177.20 ns |  64.53 ns |  0.54 |    0.01 | 0.1602 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 24,264.2 ns |    923.09 ns |  50.60 ns |  2.39 |    0.04 | 0.4883 |      - |    8592 B |        1.16 |
