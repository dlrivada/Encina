```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                  | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.431 μs | 0.0197 μs | 0.0295 μs |  1.00 |    0.00 | 0.1526 |   12864 B |        1.00 |
| Stream_MediumDataset_100Items           |  59.696 μs | 0.1154 μs | 0.1618 μs |  7.08 |    0.03 | 1.0376 |   87024 B |        6.76 |
| Stream_LargeDataset_1000Items           | 570.381 μs | 1.9590 μs | 2.9321 μs | 67.65 |    0.41 | 9.7656 |  828626 B |       64.41 |
| Stream_WithPipelineBehaviors            |  43.051 μs | 0.0788 μs | 0.1155 μs |  5.11 |    0.02 | 0.6104 |   51552 B |        4.01 |
| Stream_MaterializeToList_100Items       |  62.366 μs | 0.2011 μs | 0.3010 μs |  7.40 |    0.04 | 1.0986 |   96840 B |        7.53 |
| Stream_CountOnly_NoMaterialization      |  59.298 μs | 0.0881 μs | 0.1291 μs |  7.03 |    0.03 | 1.0376 |   87024 B |        6.76 |
| Stream_WithCancellation_EarlyExit       |  86.849 μs | 0.2529 μs | 0.3707 μs | 10.30 |    0.06 | 1.2207 |  102800 B |        7.99 |
| Stream_DirectHandlerInvocation_NoEncina |   3.092 μs | 0.0186 μs | 0.0278 μs |  0.37 |    0.00 | 0.0038 |     400 B |        0.03 |
