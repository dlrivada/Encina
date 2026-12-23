```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  10.948 μs |  0.9330 μs | 0.0511 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  74.256 μs |  9.2215 μs | 0.5055 μs |  6.78 |    0.05 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 735.762 μs | 63.9784 μs | 3.5069 μs | 67.20 |    0.39 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  63.539 μs | 15.3886 μs | 0.8435 μs |  5.80 |    0.07 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  79.258 μs |  4.2152 μs | 0.2311 μs |  7.24 |    0.03 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  75.997 μs | 10.2652 μs | 0.5627 μs |  6.94 |    0.05 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 111.219 μs |  8.3120 μs | 0.4556 μs | 10.16 |    0.05 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.336 μs |  0.0805 μs | 0.0044 μs |  0.30 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
