```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.94 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error    | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |---------:|---------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Validate: adequacy decision (fast path)&#39; | 1.861 μs | 1.276 μs | 0.0699 μs |  1.00 |    0.00 |    1 | 0.0114 | 0.0095 |     992 B |        1.00 |
| &#39;Validate: approved transfer&#39;             | 2.981 μs | 1.741 μs | 0.0954 μs |  1.60 |    0.07 |    2 | 0.0191 | 0.0153 |    1864 B |        1.88 |
| &#39;Validate: SCC agreement&#39;                 | 4.640 μs | 1.633 μs | 0.0895 μs |  2.49 |    0.09 |    3 | 0.0305 | 0.0229 |    2640 B |        2.66 |
| &#39;Validate: TIA (deep cascade)&#39;            | 5.023 μs | 2.921 μs | 0.1601 μs |  2.70 |    0.12 |    3 | 0.0305 | 0.0229 |    2952 B |        2.98 |
| &#39;Validate: block (full cascade)&#39;          | 4.425 μs | 3.518 μs | 0.1928 μs |  2.38 |    0.12 |    3 | 0.0305 | 0.0229 |    2944 B |        2.97 |
