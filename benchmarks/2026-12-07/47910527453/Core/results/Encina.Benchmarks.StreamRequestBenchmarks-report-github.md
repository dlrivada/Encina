```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.953 μs |   1.473 μs | 0.0807 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  66.545 μs |  38.977 μs | 2.1365 μs |  7.43 |    0.21 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 623.564 μs | 149.238 μs | 8.1802 μs | 69.65 |    0.96 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  50.684 μs |   4.850 μs | 0.2658 μs |  5.66 |    0.05 |  2.9907 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  73.519 μs |   6.522 μs | 0.3575 μs |  8.21 |    0.07 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  67.619 μs |   7.097 μs | 0.3890 μs |  7.55 |    0.07 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       |  92.337 μs |  13.250 μs | 0.7263 μs | 10.31 |    0.11 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.097 μs |   1.305 μs | 0.0715 μs |  0.35 |    0.01 |  0.0229 |      - |     384 B |        0.03 |
