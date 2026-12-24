```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.33GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.12 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 19.752 ns | 2.0715 ns | 0.1135 ns |  0.61 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.660 ns | 0.2351 ns | 0.0129 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 11.411 ns | 3.4355 ns | 0.1883 ns |  0.35 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 32.154 ns | 5.6078 ns | 0.3074 ns |  1.00 | 0.0033 |      56 B |        1.00 |
