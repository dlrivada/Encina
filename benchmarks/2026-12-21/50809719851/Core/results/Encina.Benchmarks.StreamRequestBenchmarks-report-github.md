```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   7.497 μs |  0.6181 μs | 0.0339 μs |  1.00 |    0.00 | 0.1450 |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  53.494 μs |  3.0385 μs | 0.1666 μs |  7.14 |    0.03 | 0.9766 |   85208 B |        6.82 |
| Stream_LargeDataset_1000Items           | 510.615 μs | 16.6833 μs | 0.9145 μs | 68.11 |    0.29 | 8.7891 |  812410 B |       65.06 |
| Stream_WithPipelineBehaviors            |  38.367 μs |  1.7159 μs | 0.0941 μs |  5.12 |    0.02 | 0.5493 |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  57.215 μs |  1.6256 μs | 0.0891 μs |  7.63 |    0.03 | 1.1597 |   99840 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  53.526 μs |  1.2597 μs | 0.0690 μs |  7.14 |    0.03 | 0.9766 |   85208 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  79.915 μs |  0.9303 μs | 0.0510 μs | 10.66 |    0.04 | 1.0986 |  100672 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.395 μs |  0.1020 μs | 0.0056 μs |  0.32 |    0.00 | 0.0038 |     352 B |        0.03 |
