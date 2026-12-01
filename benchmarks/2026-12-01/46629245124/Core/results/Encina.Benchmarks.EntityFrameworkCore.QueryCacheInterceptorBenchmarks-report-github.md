```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.04 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     | 11,690.8 ns |    481.86 ns | 286.75 ns |  1.00 |    0.00 | 0.0763 | 0.0610 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 20,320.9 ns |    801.58 ns | 530.20 ns |  1.74 |    0.06 | 0.1526 | 0.1221 |   16128 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 17,528.6 ns |    596.35 ns | 394.45 ns |  1.50 |    0.05 | 0.1526 | 0.1221 |   16304 B |        1.99 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     | 12,286.3 ns |    324.26 ns | 214.48 ns |  1.05 |    0.03 | 0.0763 | 0.0610 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    199.8 ns |      0.29 ns |   0.15 ns |  0.02 |    0.00 | 0.0014 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  4,868.1 ns |     12.45 ns |   8.23 ns |  0.42 |    0.01 | 0.0305 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 20,849.3 ns |     69.84 ns |  41.56 ns |  1.78 |    0.04 | 0.0916 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |              |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           | 12,229.7 ns |  1,646.63 ns |  90.26 ns |  1.00 |    0.00 | 0.0763 | 0.0610 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 20,235.3 ns |  6,912.69 ns | 378.91 ns |  1.65 |    0.03 | 0.1526 | 0.1221 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 17,576.3 ns | 10,994.25 ns | 602.63 ns |  1.44 |    0.04 | 0.1526 | 0.1221 |   15280 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           | 12,104.4 ns |  3,224.65 ns | 176.75 ns |  0.99 |    0.01 | 0.0763 | 0.0610 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    199.6 ns |      3.99 ns |   0.22 ns |  0.02 |    0.00 | 0.0014 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  4,948.3 ns |     62.66 ns |   3.43 ns |  0.40 |    0.00 | 0.0305 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 21,933.8 ns |    968.87 ns |  53.11 ns |  1.79 |    0.01 | 0.0916 |      - |    8592 B |        1.16 |
