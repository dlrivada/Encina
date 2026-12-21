```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     |  8,095.3 ns |    587.20 ns | 388.39 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 14,148.0 ns |  1,326.73 ns | 877.55 ns |  1.75 |    0.13 | 0.8545 | 0.2899 |   15360 B |        1.88 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 12,247.2 ns |    657.35 ns | 434.80 ns |  1.52 |    0.09 | 0.9003 | 0.2289 |   16048 B |        1.96 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     |  8,674.5 ns |    964.61 ns | 574.02 ns |  1.07 |    0.08 | 0.4425 | 0.1526 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    197.1 ns |      3.54 ns |   2.34 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  4,273.0 ns |     80.95 ns |  48.17 ns |  0.53 |    0.02 | 0.1602 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 18,484.3 ns |    208.14 ns | 123.86 ns |  2.29 |    0.10 | 0.4883 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |              |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           |  9,923.0 ns |  2,019.36 ns | 110.69 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 19,058.2 ns | 14,742.88 ns | 808.11 ns |  1.92 |    0.07 | 0.8545 | 0.2747 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 14,234.3 ns |  8,708.70 ns | 477.35 ns |  1.43 |    0.04 | 0.9003 | 0.2289 |   15280 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           | 10,661.0 ns |  1,988.31 ns | 108.99 ns |  1.07 |    0.01 | 0.4425 | 0.1526 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    187.7 ns |     12.05 ns |   0.66 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  4,286.4 ns |  3,001.24 ns | 164.51 ns |  0.43 |    0.01 | 0.1602 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 18,477.6 ns |    172.28 ns |   9.44 ns |  1.86 |    0.02 | 0.4883 |      - |    8592 B |        1.16 |
