```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   5.926 μs |   1.1599 μs | 0.0636 μs |  1.00 |    0.00 |  0.7401 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  45.801 μs |  11.9812 μs | 0.6567 μs |  7.73 |    0.12 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 406.029 μs | 166.6728 μs | 9.1359 μs | 68.53 |    1.48 | 48.3398 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  36.815 μs |  21.5583 μs | 1.1817 μs |  6.21 |    0.18 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  45.266 μs |  26.8797 μs | 1.4734 μs |  7.64 |    0.23 |  5.9204 | 0.0610 |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  44.683 μs |   7.4657 μs | 0.4092 μs |  7.54 |    0.09 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  64.915 μs |   0.7884 μs | 0.0432 μs | 10.96 |    0.10 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   1.992 μs |   0.7799 μs | 0.0427 μs |  0.34 |    0.01 |  0.0191 |      - |     352 B |        0.03 |
