```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.44 GB Available
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     |  9,208.2 ns |    945.51 ns | 625.40 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    8344 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 15,264.7 ns |    714.38 ns | 425.12 ns |  1.66 |    0.12 | 0.8545 | 0.2747 |   16360 B |        1.96 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 13,406.9 ns |    642.60 ns | 425.04 ns |  1.46 |    0.11 | 0.9155 | 0.2289 |   16240 B |        1.95 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     |  8,934.2 ns |    823.17 ns | 544.47 ns |  0.97 |    0.09 | 0.4578 | 0.1526 |    8488 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    636.5 ns |     23.85 ns |  15.77 ns |  0.07 |    0.00 | 0.0067 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  4,448.5 ns |    190.14 ns | 125.77 ns |  0.49 |    0.03 | 0.1602 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 19,171.9 ns |    431.18 ns | 225.51 ns |  2.09 |    0.14 | 0.4883 |      - |    8592 B |        1.03 |
|                                       |            |                |             |             |              |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           |  8,778.3 ns | 13,620.07 ns | 746.56 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    7576 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 12,974.4 ns | 16,835.17 ns | 922.79 ns |  1.49 |    0.15 | 0.8698 | 0.2899 |   14568 B |        1.92 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 11,626.0 ns | 13,881.05 ns | 760.87 ns |  1.33 |    0.13 | 0.9155 | 0.2289 |   15472 B |        2.04 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           |  8,440.6 ns |  9,726.41 ns | 533.14 ns |  0.97 |    0.09 | 0.4578 | 0.1526 |    7720 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    650.0 ns |    459.78 ns |  25.20 ns |  0.07 |    0.01 | 0.0067 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  4,275.9 ns |    620.46 ns |  34.01 ns |  0.49 |    0.04 | 0.1602 |      - |    2712 B |        0.36 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 18,919.6 ns |  7,068.98 ns | 387.47 ns |  2.17 |    0.17 | 0.4883 |      - |    8592 B |        1.13 |
