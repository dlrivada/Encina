```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                                | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     | 14,769.9 ns |    244.06 ns |   145.23 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    8192 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 25,016.8 ns |    645.85 ns |   384.34 ns |  1.69 |    0.03 | 0.8545 | 0.2747 |   16128 B |        1.97 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 20,943.6 ns |    183.59 ns |   109.25 ns |  1.42 |    0.01 | 0.8850 | 0.2136 |   16304 B |        1.99 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     | 14,217.7 ns |  1,688.88 ns | 1,117.09 ns |  0.96 |    0.07 | 0.4425 | 0.1526 |    8336 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     |    212.7 ns |      0.48 ns |     0.25 ns |  0.01 |    0.00 | 0.0072 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     |  5,485.0 ns |     16.96 ns |     8.87 ns |  0.37 |    0.00 | 0.1602 |      - |    2712 B |        0.33 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 24,285.0 ns |     30.14 ns |    15.76 ns |  1.64 |    0.02 | 0.4883 |      - |    8592 B |        1.05 |
|                                       |            |                |             |             |              |             |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | ShortRun   | 3              | 1           | 11,359.8 ns |  1,075.45 ns |    58.95 ns |  1.00 |    0.00 | 0.4425 | 0.1526 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | ShortRun   | 3              | 1           | 19,376.1 ns | 10,646.27 ns |   583.56 ns |  1.71 |    0.05 | 0.8545 | 0.2747 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | ShortRun   | 3              | 1           | 17,358.4 ns |  5,939.29 ns |   325.55 ns |  1.53 |    0.03 | 0.8850 | 0.2136 |   15281 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | ShortRun   | 3              | 1           | 11,680.6 ns |  6,299.47 ns |   345.30 ns |  1.03 |    0.03 | 0.4425 | 0.1526 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | ShortRun   | 3              | 1           |    210.4 ns |      9.90 ns |     0.54 ns |  0.02 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | ShortRun   | 3              | 1           |  5,592.4 ns |    265.02 ns |    14.53 ns |  0.49 |    0.00 | 0.1602 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | ShortRun   | 3              | 1           | 24,247.9 ns |    563.46 ns |    30.89 ns |  2.13 |    0.01 | 0.4883 |      - |    8592 B |        1.16 |
