```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.44 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   9.649 μs |  0.6719 μs | 0.0368 μs |  1.00 |    0.00 | 0.1373 |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  69.565 μs | 14.6178 μs | 0.8013 μs |  7.21 |    0.08 | 0.9766 |   85208 B |        6.82 |
| Stream_LargeDataset_1000Items           | 665.101 μs | 45.5826 μs | 2.4985 μs | 68.93 |    0.32 | 8.7891 |  812410 B |       65.06 |
| Stream_WithPipelineBehaviors            |  49.069 μs |  4.8524 μs | 0.2660 μs |  5.09 |    0.03 | 0.5493 |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  76.504 μs |  1.3721 μs | 0.0752 μs |  7.93 |    0.03 | 1.0986 |   99840 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  70.045 μs | 32.9214 μs | 1.8045 μs |  7.26 |    0.16 | 0.9766 |   85208 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 105.907 μs |  9.4289 μs | 0.5168 μs | 10.98 |    0.06 | 1.0986 |  100672 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.033 μs |  0.0640 μs | 0.0035 μs |  0.31 |    0.00 | 0.0038 |     352 B |        0.03 |
