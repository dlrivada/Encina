```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.44GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.527 μs |  0.5460 μs | 0.0299 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  64.404 μs | 34.6549 μs | 1.8995 μs |  7.55 |    0.19 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 588.838 μs | 57.5282 μs | 3.1533 μs | 69.05 |    0.38 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  48.431 μs | 10.9811 μs | 0.6019 μs |  5.68 |    0.06 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  65.451 μs | 21.6615 μs | 1.1873 μs |  7.68 |    0.12 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  60.928 μs |  8.8409 μs | 0.4846 μs |  7.15 |    0.05 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  89.108 μs |  4.1496 μs | 0.2275 μs | 10.45 |    0.04 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.880 μs |  0.8267 μs | 0.0453 μs |  0.34 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
