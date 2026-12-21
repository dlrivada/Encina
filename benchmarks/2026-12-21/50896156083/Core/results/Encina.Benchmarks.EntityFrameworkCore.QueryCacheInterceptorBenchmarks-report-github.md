```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     |  7,598.9 ns |    266.09 ns |   176.00 ns |  1.00 |    0.00 | 0.4425 | 0.1450 |    7808 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 12,967.0 ns |    494.19 ns |   294.08 ns |  1.71 |    0.05 | 0.8545 | 0.2899 |   15360 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 11,381.8 ns |    596.27 ns |   311.86 ns |  1.50 |    0.05 | 0.9003 | 0.2289 |   16048 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     |  8,768.9 ns |    396.78 ns |   262.44 ns |  1.15 |    0.04 | 0.4425 | 0.1526 |    8336 B |        1.07 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    184.3 ns |      3.86 ns |     2.30 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  4,261.6 ns |     61.74 ns |    36.74 ns |  0.56 |    0.01 | 0.1602 |      - |    2712 B |        0.35 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 18,751.6 ns |    321.05 ns |   212.35 ns |  2.47 |    0.06 | 0.4883 |      - |    8592 B |        1.10 |
|                                       |            |                |             |             |              |             |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           |  9,656.6 ns | 20,383.22 ns | 1,117.27 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 17,911.5 ns | 18,590.05 ns | 1,018.98 ns |  1.87 |    0.21 | 0.8545 | 0.2747 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 13,511.7 ns |  6,400.91 ns |   350.86 ns |  1.41 |    0.14 | 0.9003 | 0.2289 |   15280 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           |  9,881.3 ns | 13,983.03 ns |   766.46 ns |  1.03 |    0.12 | 0.4425 | 0.1526 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    187.3 ns |     56.24 ns |     3.08 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  4,110.0 ns |    729.97 ns |    40.01 ns |  0.43 |    0.04 | 0.1602 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 18,261.1 ns | 10,225.56 ns |   560.50 ns |  1.91 |    0.20 | 0.4883 |      - |    8592 B |        1.16 |
