```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.91GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreateChangeEvent          | 29.461 ns | 0.2702 ns | 0.3875 ns |  0.83 |    0.01 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  1.817 ns | 0.0261 ns | 0.0383 ns |  0.05 |    0.00 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 15.462 ns | 0.3737 ns | 0.5594 ns |  0.44 |    0.02 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 35.333 ns | 0.0887 ns | 0.1273 ns |  1.00 |    0.01 | 0.0007 |      56 B |        1.00 |
