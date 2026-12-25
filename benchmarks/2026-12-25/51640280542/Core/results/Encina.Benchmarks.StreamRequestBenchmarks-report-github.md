```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.22 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   7.569 μs |  0.2192 μs | 0.0120 μs |  1.00 |    0.00 | 0.1450 |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  53.971 μs |  3.2366 μs | 0.1774 μs |  7.13 |    0.02 | 0.9766 |   85208 B |        6.82 |
| Stream_LargeDataset_1000Items           | 508.873 μs | 84.1181 μs | 4.6108 μs | 67.23 |    0.54 | 8.7891 |  812410 B |       65.06 |
| Stream_WithPipelineBehaviors            |  37.374 μs |  0.8737 μs | 0.0479 μs |  4.94 |    0.01 | 0.5493 |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  58.656 μs |  9.4550 μs | 0.5183 μs |  7.75 |    0.06 | 1.1597 |   99840 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  52.755 μs |  5.2914 μs | 0.2900 μs |  6.97 |    0.03 | 0.9766 |   85208 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  80.739 μs |  6.3635 μs | 0.3488 μs | 10.67 |    0.04 | 1.0986 |  100672 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.385 μs |  0.1081 μs | 0.0059 μs |  0.32 |    0.00 | 0.0038 |     352 B |        0.03 |
