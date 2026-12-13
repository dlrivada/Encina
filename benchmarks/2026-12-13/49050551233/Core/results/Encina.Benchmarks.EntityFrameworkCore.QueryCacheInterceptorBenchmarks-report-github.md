```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                                | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------ |------------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     | 3           | 14,259.4 ns | 402.65 ns | 266.33 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 3           | 23,339.1 ns | 418.87 ns | 219.07 ns |  1.64 |    0.03 | 0.8545 | 0.2747 |   16128 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 3           | 25,356.6 ns | 509.09 ns | 336.73 ns |  1.78 |    0.04 | 0.8850 | 0.2136 |   16305 B |        1.99 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     | 3           | 14,647.4 ns | 321.30 ns | 212.52 ns |  1.03 |    0.02 | 0.4425 | 0.1526 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     | 3           |    291.8 ns |   0.77 ns |   0.46 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     | 3           |  7,084.7 ns |  45.40 ns |  23.75 ns |  0.50 |    0.01 | 0.1602 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 3           | 30,558.9 ns |  53.13 ns |  31.62 ns |  2.14 |    0.04 | 0.4883 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |             |           |           |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | MediumRun  | 15             | 2           | 10          | 13,670.3 ns | 304.78 ns | 456.18 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | MediumRun  | 15             | 2           | 10          | 22,269.8 ns | 507.14 ns | 743.35 ns |  1.63 |    0.08 | 0.8545 | 0.2747 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | MediumRun  | 15             | 2           | 10          | 24,855.9 ns | 224.68 ns | 329.33 ns |  1.82 |    0.06 | 0.8850 | 0.2136 |   15281 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | MediumRun  | 15             | 2           | 10          | 13,725.7 ns | 291.43 ns | 417.96 ns |  1.01 |    0.04 | 0.4425 | 0.1526 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | MediumRun  | 15             | 2           | 10          |    286.5 ns |   3.51 ns |   4.92 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | MediumRun  | 15             | 2           | 10          |  7,073.8 ns |  18.77 ns |  26.92 ns |  0.52 |    0.02 | 0.1602 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | MediumRun  | 15             | 2           | 10          | 31,125.6 ns | 362.65 ns | 508.38 ns |  2.28 |    0.08 | 0.4883 |      - |    8592 B |        1.16 |
