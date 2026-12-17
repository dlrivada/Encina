```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   7.406 μs |  0.2712 μs | 0.0149 μs |  1.00 |    0.00 | 0.1450 |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  52.682 μs |  2.0258 μs | 0.1110 μs |  7.11 |    0.02 | 0.9766 |   85208 B |        6.82 |
| Stream_LargeDataset_1000Items           | 504.670 μs | 11.3552 μs | 0.6224 μs | 68.14 |    0.14 | 8.7891 |  812410 B |       65.06 |
| Stream_WithPipelineBehaviors            |  37.914 μs |  1.6532 μs | 0.0906 μs |  5.12 |    0.01 | 0.5493 |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  57.377 μs |  4.4590 μs | 0.2444 μs |  7.75 |    0.03 | 1.1597 |   99840 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  52.930 μs |  3.5765 μs | 0.1960 μs |  7.15 |    0.03 | 0.9766 |   85208 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  79.920 μs |  4.1229 μs | 0.2260 μs | 10.79 |    0.03 | 1.0986 |  100672 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.473 μs |  0.0248 μs | 0.0014 μs |  0.33 |    0.00 | 0.0038 |     352 B |        0.03 |
