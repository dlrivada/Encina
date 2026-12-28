```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  10.079 μs |  0.8622 μs | 0.0473 μs |  1.00 |    0.00 | 0.1373 |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  72.511 μs | 21.9350 μs | 1.2023 μs |  7.19 |    0.11 | 0.9766 |   85208 B |        6.82 |
| Stream_LargeDataset_1000Items           | 694.729 μs | 38.5698 μs | 2.1141 μs | 68.93 |    0.33 | 8.7891 |  812410 B |       65.06 |
| Stream_WithPipelineBehaviors            |  53.266 μs | 15.6290 μs | 0.8567 μs |  5.28 |    0.08 | 0.5493 |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  78.681 μs | 31.8346 μs | 1.7450 μs |  7.81 |    0.15 | 1.0986 |   99840 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  72.979 μs |  3.8346 μs | 0.2102 μs |  7.24 |    0.03 | 0.9766 |   85208 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 110.072 μs | 32.0782 μs | 1.7583 μs | 10.92 |    0.16 | 1.0986 |  100672 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.133 μs |  0.2548 μs | 0.0140 μs |  0.31 |    0.00 | 0.0038 |     352 B |        0.03 |
