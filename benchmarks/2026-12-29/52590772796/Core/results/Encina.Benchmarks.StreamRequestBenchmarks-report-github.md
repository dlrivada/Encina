```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   5.735 μs |  1.0970 μs | 0.0601 μs |  1.00 |    0.00 |  0.7401 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  39.033 μs |  6.9909 μs | 0.3832 μs |  6.81 |    0.08 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 380.321 μs | 64.2725 μs | 3.5230 μs | 66.32 |    0.80 | 48.3398 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  36.637 μs |  8.6974 μs | 0.4767 μs |  6.39 |    0.09 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  44.941 μs | 25.4047 μs | 1.3925 μs |  7.84 |    0.22 |  5.9204 | 0.0610 |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  40.494 μs |  1.3911 μs | 0.0762 μs |  7.06 |    0.06 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  60.029 μs | 22.8481 μs | 1.2524 μs | 10.47 |    0.21 |  5.9814 | 0.1831 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   1.895 μs |  0.8378 μs | 0.0459 μs |  0.33 |    0.01 |  0.0191 |      - |     352 B |        0.03 |
