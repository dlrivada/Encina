```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.35GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     | 14,781.5 ns |   414.26 ns | 274.01 ns |  1.00 |    0.00 | 0.2899 | 0.1373 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 24,686.3 ns |   198.02 ns | 117.84 ns |  1.67 |    0.03 | 0.5493 | 0.2747 |   16128 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 27,513.8 ns |   213.69 ns | 111.76 ns |  1.86 |    0.03 | 0.5798 | 0.1831 |   16305 B |        1.99 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     | 14,922.3 ns |   300.21 ns | 178.65 ns |  1.01 |    0.02 | 0.2899 | 0.1373 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    300.1 ns |     2.37 ns |   1.56 ns |  0.02 |    0.00 | 0.0048 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  6,665.7 ns |    12.39 ns |   6.48 ns |  0.45 |    0.01 | 0.1068 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 28,044.3 ns |    92.48 ns |  61.17 ns |  1.90 |    0.03 | 0.3357 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |             |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           | 14,599.8 ns | 4,315.71 ns | 236.56 ns |  1.00 |    0.00 | 0.2899 | 0.1373 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 25,451.2 ns | 2,674.19 ns | 146.58 ns |  1.74 |    0.03 | 0.5493 | 0.2747 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 27,647.4 ns | 2,733.72 ns | 149.84 ns |  1.89 |    0.03 | 0.5798 | 0.1831 |   15281 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           | 15,291.8 ns |   344.05 ns |  18.86 ns |  1.05 |    0.01 | 0.2899 | 0.1373 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    317.8 ns |    66.49 ns |   3.64 ns |  0.02 |    0.00 | 0.0048 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  6,631.2 ns |   651.71 ns |  35.72 ns |  0.45 |    0.01 | 0.1068 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 27,883.3 ns | 1,172.96 ns |  64.29 ns |  1.91 |    0.03 | 0.3357 |      - |    8592 B |        1.16 |
