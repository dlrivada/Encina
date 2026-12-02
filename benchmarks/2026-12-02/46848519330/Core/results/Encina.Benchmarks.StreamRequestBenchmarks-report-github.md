```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.069 μs |  0.6182 μs | 0.0339 μs |  1.00 |    0.00 | 0.1373 |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  60.662 μs | 12.3292 μs | 0.6758 μs |  7.52 |    0.08 | 0.9766 |   85400 B |        6.74 |
| Stream_LargeDataset_1000Items           | 574.249 μs | 23.6936 μs | 1.2987 μs | 71.16 |    0.29 | 8.7891 |  812602 B |       64.09 |
| Stream_WithPipelineBehaviors            |  44.924 μs | 22.3324 μs | 1.2241 μs |  5.57 |    0.13 | 0.5493 |   50312 B |        3.97 |
| Stream_MaterializeToList_100Items       |  64.915 μs |  2.4646 μs | 0.1351 μs |  8.04 |    0.03 | 1.0986 |   94432 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  62.159 μs | 11.2798 μs | 0.6183 μs |  7.70 |    0.07 | 0.9766 |   85400 B |        6.74 |
| Stream_WithCancellation_EarlyExit       |  92.691 μs | 20.4414 μs | 1.1205 μs | 11.49 |    0.13 | 1.0986 |  100864 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   2.796 μs |  0.4603 μs | 0.0252 μs |  0.35 |    0.00 | 0.0038 |     384 B |        0.03 |
