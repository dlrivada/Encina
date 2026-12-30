```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.25 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     |  9,994.7 ns |    532.64 ns | 352.31 ns |  1.00 |    0.00 | 0.0763 | 0.0610 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 17,726.2 ns |    627.32 ns | 414.93 ns |  1.78 |    0.07 | 0.1526 | 0.1221 |   16128 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 17,504.0 ns |    571.83 ns | 378.23 ns |  1.75 |    0.07 | 0.1526 | 0.1221 |   16304 B |        1.99 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     | 11,368.2 ns |    856.07 ns | 566.24 ns |  1.14 |    0.07 | 0.0763 | 0.0610 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    201.1 ns |      0.91 ns |   0.60 ns |  0.02 |    0.00 | 0.0014 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  4,883.9 ns |     19.51 ns |  11.61 ns |  0.49 |    0.02 | 0.0305 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 20,768.5 ns |     51.28 ns |  30.52 ns |  2.08 |    0.07 | 0.0916 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |              |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           | 12,283.0 ns |  1,225.88 ns |  67.19 ns |  1.00 |    0.00 | 0.0763 | 0.0610 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 20,409.9 ns |  8,175.61 ns | 448.13 ns |  1.66 |    0.03 | 0.1526 | 0.1221 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 17,911.6 ns |  8,501.57 ns | 466.00 ns |  1.46 |    0.03 | 0.1526 | 0.1221 |   15280 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           | 12,027.0 ns | 10,586.22 ns | 580.27 ns |  0.98 |    0.04 | 0.0763 | 0.0610 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    203.7 ns |      4.65 ns |   0.25 ns |  0.02 |    0.00 | 0.0014 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  4,871.7 ns |    409.57 ns |  22.45 ns |  0.40 |    0.00 | 0.0305 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 20,746.6 ns |  1,435.58 ns |  78.69 ns |  1.69 |    0.01 | 0.0916 |      - |    8592 B |        1.16 |
