```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 18.098 ns | 3.6919 ns | 0.2024 ns |  0.61 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.514 ns | 0.1713 ns | 0.0094 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 10.685 ns | 1.3355 ns | 0.0732 ns |  0.36 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 29.835 ns | 1.6723 ns | 0.0917 ns |  1.00 | 0.0033 |      56 B |        1.00 |
