```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     | 10,054.3 ns |   504.65 ns | 333.80 ns |  1.00 |    0.00 | 0.0763 | 0.0610 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 18,205.2 ns |   882.59 ns | 583.78 ns |  1.81 |    0.08 | 0.1526 | 0.1221 |   16128 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 15,963.8 ns |   416.72 ns | 275.63 ns |  1.59 |    0.06 | 0.1526 | 0.1221 |   16304 B |        1.99 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     | 10,285.4 ns |   576.10 ns | 342.83 ns |  1.02 |    0.05 | 0.0763 | 0.0610 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    196.3 ns |     2.29 ns |   1.52 ns |  0.02 |    0.00 | 0.0014 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  4,729.5 ns |    54.08 ns |  35.77 ns |  0.47 |    0.02 | 0.0305 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 20,489.9 ns |    65.51 ns |  43.33 ns |  2.04 |    0.07 | 0.0916 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |             |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           | 10,473.7 ns | 8,624.51 ns | 472.74 ns |  1.00 |    0.00 | 0.0763 | 0.0610 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 17,212.8 ns | 8,138.77 ns | 446.11 ns |  1.65 |    0.07 | 0.1526 | 0.1221 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 16,381.6 ns | 7,673.23 ns | 420.60 ns |  1.57 |    0.07 | 0.1526 | 0.1221 |   15280 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           | 10,347.6 ns | 4,238.57 ns | 232.33 ns |  0.99 |    0.04 | 0.0763 | 0.0610 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    201.5 ns |     2.30 ns |   0.13 ns |  0.02 |    0.00 | 0.0014 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  4,831.0 ns |   113.07 ns |   6.20 ns |  0.46 |    0.02 | 0.0305 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 20,357.8 ns |   558.66 ns |  30.62 ns |  1.95 |    0.07 | 0.0916 |      - |    8592 B |        1.16 |
