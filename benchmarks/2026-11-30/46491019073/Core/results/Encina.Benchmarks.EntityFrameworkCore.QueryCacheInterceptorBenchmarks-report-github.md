```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     | 10,758.8 ns |    404.70 ns |   267.69 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    8344 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 18,661.1 ns |    529.05 ns |   349.93 ns |  1.74 |    0.05 | 0.8545 | 0.2747 |   16360 B |        1.96 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 14,526.8 ns |    991.39 ns |   655.75 ns |  1.35 |    0.07 | 0.9155 | 0.2289 |   16240 B |        1.95 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     |  9,780.2 ns |    940.39 ns |   622.01 ns |  0.91 |    0.06 | 0.4578 | 0.1526 |    8488 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    680.8 ns |     20.03 ns |    13.25 ns |  0.06 |    0.00 | 0.0067 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  4,631.1 ns |     54.22 ns |    32.26 ns |  0.43 |    0.01 | 0.1602 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 19,698.1 ns |    196.08 ns |   129.70 ns |  1.83 |    0.04 | 0.4883 |      - |    8592 B |        1.03 |
|                                       |            |                |             |             |              |             |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           |  9,980.5 ns |  6,106.15 ns |   334.70 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    7576 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 19,602.0 ns | 28,588.87 ns | 1,567.05 ns |  1.97 |    0.15 | 0.8545 | 0.2747 |   14568 B |        1.92 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 14,602.9 ns |  3,685.63 ns |   202.02 ns |  1.46 |    0.05 | 0.9155 | 0.2289 |   15472 B |        2.04 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           | 10,182.8 ns |  4,671.49 ns |   256.06 ns |  1.02 |    0.04 | 0.4578 | 0.1526 |    7720 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    665.0 ns |     40.87 ns |     2.24 ns |  0.07 |    0.00 | 0.0067 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  4,633.9 ns |  1,261.79 ns |    69.16 ns |  0.46 |    0.01 | 0.1602 |      - |    2712 B |        0.36 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 20,204.9 ns | 16,224.18 ns |   889.30 ns |  2.03 |    0.10 | 0.4883 |      - |    8592 B |        1.13 |
