```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     |  7,979.5 ns |   229.93 ns | 136.83 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 13,967.3 ns | 1,131.93 ns | 748.70 ns |  1.75 |    0.09 | 0.8545 | 0.2747 |   16128 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 12,067.3 ns |   511.48 ns | 304.37 ns |  1.51 |    0.04 | 0.9003 | 0.2289 |   16048 B |        1.96 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     |  8,326.0 ns |   179.29 ns | 118.59 ns |  1.04 |    0.02 | 0.4425 | 0.1526 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    180.3 ns |     3.67 ns |   1.92 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  4,052.6 ns |    57.61 ns |  38.10 ns |  0.51 |    0.01 | 0.1602 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 17,878.2 ns |   480.08 ns | 285.69 ns |  2.24 |    0.05 | 0.4883 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |             |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           |  8,185.7 ns | 5,157.24 ns | 282.69 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 14,456.3 ns | 6,022.56 ns | 330.12 ns |  1.77 |    0.06 | 0.8545 | 0.2899 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 12,033.9 ns | 2,064.58 ns | 113.17 ns |  1.47 |    0.05 | 0.9003 | 0.2289 |   15280 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           |  8,373.9 ns |   890.52 ns |  48.81 ns |  1.02 |    0.03 | 0.4425 | 0.1526 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    175.0 ns |    32.59 ns |   1.79 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  4,053.8 ns | 1,074.90 ns |  58.92 ns |  0.50 |    0.02 | 0.1602 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 17,819.1 ns | 2,692.66 ns | 147.59 ns |  2.18 |    0.07 | 0.4883 |      - |    8592 B |        1.16 |
