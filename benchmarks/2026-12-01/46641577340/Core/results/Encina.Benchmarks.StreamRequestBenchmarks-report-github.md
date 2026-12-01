```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.870 μs |  0.1524 μs | 0.0084 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  65.056 μs |  8.9867 μs | 0.4926 μs |  7.33 |    0.05 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 630.185 μs | 84.9661 μs | 4.6573 μs | 71.05 |    0.46 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  51.753 μs |  3.5906 μs | 0.1968 μs |  5.83 |    0.02 |  2.9907 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  69.844 μs | 20.8073 μs | 1.1405 μs |  7.87 |    0.11 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  65.143 μs |  9.1708 μs | 0.5027 μs |  7.34 |    0.05 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       |  91.910 μs |  4.5980 μs | 0.2520 μs | 10.36 |    0.03 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.055 μs |  0.8818 μs | 0.0483 μs |  0.34 |    0.00 |  0.0229 |      - |     384 B |        0.03 |
