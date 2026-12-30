```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error        | StdDev       | Median     | Allocated |
|--------------------------------------- |-----------:|-------------:|-------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,318.0 ns |  29,866.0 ns |  1,637.06 ns | 5,487.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   314.3 ns |   3,479.0 ns |    190.69 ns |   240.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,270.7 ns |  58,099.1 ns |  3,184.61 ns | 2,716.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   327.7 ns |   6,168.6 ns |    338.12 ns |   140.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   654.3 ns |   1,176.9 ns |     64.51 ns |   645.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   257.3 ns |   1,401.4 ns |     76.81 ns |   241.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   198.0 ns |   1,486.2 ns |     81.46 ns |   242.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 9,286.3 ns | 258,476.7 ns | 14,167.98 ns | 1,426.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,916.0 ns |  60,168.2 ns |  3,298.02 ns | 4,728.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,617.0 ns |  56,120.3 ns |  3,076.14 ns | 4,969.0 ns |      96 B |
