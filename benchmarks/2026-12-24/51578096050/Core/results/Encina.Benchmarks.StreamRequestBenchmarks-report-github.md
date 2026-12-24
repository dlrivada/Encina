```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  10.085 μs |  0.5508 μs | 0.0302 μs |  1.00 |    0.00 | 0.1373 |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  71.102 μs |  1.4057 μs | 0.0771 μs |  7.05 |    0.02 | 0.9766 |   85208 B |        6.82 |
| Stream_LargeDataset_1000Items           | 682.245 μs | 72.6673 μs | 3.9831 μs | 67.65 |    0.38 | 8.7891 |  812410 B |       65.06 |
| Stream_WithPipelineBehaviors            |  51.681 μs |  1.8857 μs | 0.1034 μs |  5.12 |    0.02 | 0.5493 |   49992 B |        4.00 |
| Stream_MaterializeToList_100Items       |  76.956 μs |  0.8884 μs | 0.0487 μs |  7.63 |    0.02 | 1.0986 |   99840 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  72.095 μs |  3.3235 μs | 0.1822 μs |  7.15 |    0.02 | 0.9766 |   85208 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 108.373 μs |  8.2848 μs | 0.4541 μs | 10.75 |    0.05 | 1.0986 |  100672 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.292 μs |  0.1464 μs | 0.0080 μs |  0.33 |    0.00 | 0.0038 |     352 B |        0.03 |
