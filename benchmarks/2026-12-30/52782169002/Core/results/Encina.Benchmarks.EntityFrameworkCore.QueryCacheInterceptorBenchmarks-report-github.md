```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     | 13,377.1 ns |    683.36 ns | 406.66 ns |  1.00 |    0.00 | 0.0763 | 0.0610 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 22,443.9 ns |    905.18 ns | 598.72 ns |  1.68 |    0.07 | 0.1526 | 0.1221 |   16128 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 19,472.4 ns |  1,085.75 ns | 718.16 ns |  1.46 |    0.07 | 0.1526 | 0.1221 |   16304 B |        1.99 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     | 13,393.2 ns |    411.70 ns | 244.99 ns |  1.00 |    0.03 | 0.0763 | 0.0610 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    202.2 ns |     15.06 ns |   9.96 ns |  0.02 |    0.00 | 0.0014 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  4,838.8 ns |    291.20 ns | 192.61 ns |  0.36 |    0.02 | 0.0305 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 20,388.4 ns |  1,173.07 ns | 775.91 ns |  1.53 |    0.07 | 0.0916 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |              |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           | 13,790.7 ns |  8,120.26 ns | 445.10 ns |  1.00 |    0.00 | 0.0763 | 0.0610 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 23,260.5 ns | 10,381.60 ns | 569.05 ns |  1.69 |    0.06 | 0.1526 | 0.1221 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 19,521.0 ns |  7,108.21 ns | 389.62 ns |  1.42 |    0.05 | 0.1526 | 0.1221 |   15280 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           | 13,490.1 ns |  8,458.31 ns | 463.63 ns |  0.98 |    0.04 | 0.0763 | 0.0610 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    201.1 ns |    198.39 ns |  10.87 ns |  0.01 |    0.00 | 0.0014 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  5,241.6 ns |  2,031.64 ns | 111.36 ns |  0.38 |    0.01 | 0.0305 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 20,772.4 ns | 16,851.27 ns | 923.68 ns |  1.51 |    0.07 | 0.0916 |      - |    8592 B |        1.16 |
