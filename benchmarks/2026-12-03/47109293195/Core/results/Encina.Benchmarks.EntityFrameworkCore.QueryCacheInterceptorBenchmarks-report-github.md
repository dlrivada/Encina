```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.39GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     | 15,214.8 ns |   572.54 ns | 378.70 ns |  1.00 |    0.00 | 0.2899 | 0.1373 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 26,754.4 ns |   881.15 ns | 582.83 ns |  1.76 |    0.06 | 0.5493 | 0.2747 |   16128 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 27,991.1 ns |   463.61 ns | 306.65 ns |  1.84 |    0.05 | 0.5798 | 0.1831 |   16305 B |        1.99 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     | 15,212.5 ns |   333.91 ns | 198.70 ns |  1.00 |    0.03 | 0.2747 | 0.1221 |    8592 B |        1.05 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    281.8 ns |     0.85 ns |   0.51 ns |  0.02 |    0.00 | 0.0048 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  6,680.4 ns |    21.80 ns |  14.42 ns |  0.44 |    0.01 | 0.1068 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 28,167.7 ns |   139.81 ns |  92.47 ns |  1.85 |    0.04 | 0.3357 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |             |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           | 15,653.3 ns | 6,102.40 ns | 334.49 ns |  1.00 |    0.00 | 0.2899 | 0.1373 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 26,506.0 ns | 5,485.46 ns | 300.68 ns |  1.69 |    0.04 | 0.5493 | 0.2747 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 28,159.9 ns | 2,291.50 ns | 125.60 ns |  1.80 |    0.03 | 0.5798 | 0.1831 |   15281 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           | 15,626.2 ns | 2,688.49 ns | 147.37 ns |  1.00 |    0.02 | 0.2899 | 0.1373 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    291.0 ns |    36.05 ns |   1.98 ns |  0.02 |    0.00 | 0.0048 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  6,610.9 ns |    78.63 ns |   4.31 ns |  0.42 |    0.01 | 0.1068 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 28,809.8 ns | 1,023.60 ns |  56.11 ns |  1.84 |    0.03 | 0.3357 |      - |    8592 B |        1.16 |
