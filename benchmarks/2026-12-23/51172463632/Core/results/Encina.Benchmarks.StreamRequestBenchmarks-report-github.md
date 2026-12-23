```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.310 μs |  0.5020 μs | 0.0275 μs |  1.00 |    0.00 | 0.1373 |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  58.578 μs |  0.4804 μs | 0.0263 μs |  7.05 |    0.02 | 0.9766 |   85208 B |        6.82 |
| Stream_LargeDataset_1000Items           | 565.386 μs | 23.0905 μs | 1.2657 μs | 68.03 |    0.24 | 8.7891 |  812410 B |       65.06 |
| Stream_WithPipelineBehaviors            |  42.316 μs | 12.1431 μs | 0.6656 μs |  5.09 |    0.07 | 0.5493 |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  61.994 μs | 25.2011 μs | 1.3814 μs |  7.46 |    0.15 | 1.0986 |   99840 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  59.358 μs |  2.4950 μs | 0.1368 μs |  7.14 |    0.02 | 0.9766 |   85208 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  89.049 μs | 21.7678 μs | 1.1932 μs | 10.72 |    0.13 | 1.0986 |  100672 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.695 μs |  0.1006 μs | 0.0055 μs |  0.32 |    0.00 | 0.0038 |     352 B |        0.03 |
