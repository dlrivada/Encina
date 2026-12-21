```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   6.103 μs |   0.6392 μs | 0.0350 μs |  1.00 |    0.00 |  0.7401 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  41.586 μs |   1.7029 μs | 0.0933 μs |  6.81 |    0.04 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 409.204 μs | 179.0449 μs | 9.8141 μs | 67.05 |    1.43 | 48.3398 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  36.425 μs |   5.8476 μs | 0.3205 μs |  5.97 |    0.05 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  46.112 μs |   7.0982 μs | 0.3891 μs |  7.56 |    0.07 |  5.9204 | 0.0610 |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  42.085 μs |  12.4286 μs | 0.6813 μs |  6.90 |    0.10 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  60.582 μs |   4.2158 μs | 0.2311 μs |  9.93 |    0.06 |  5.9814 | 0.1831 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   1.875 μs |   0.1220 μs | 0.0067 μs |  0.31 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
