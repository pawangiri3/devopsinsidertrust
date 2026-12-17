# DevOpsInsiderTrust – Sprint 1

## Local run

1. Start infrastructure:

```powershell
cd deployment/docker
docker compose up -d
cd ../..
```

2. Start User Service:

```powershell
dotnet run --project services/user-service --urls http://localhost:5001
```

3. Start API Gateway in another terminal:

```powershell
dotnet run --project api-gateway --urls http://localhost:5000
```

4. Start Frontend:

```powershell
cd frontend
npm run dev
```

## Initial endpoints

- Gateway health: `http://localhost:5000/health`
- User service health: `http://localhost:5001/health`
- Swagger: `http://localhost:5001/swagger`
- Register: `POST http://localhost:5000/api/v1/users/register`
- Login: `POST http://localhost:5000/api/v1/users/login`
- Profile: `GET http://localhost:5000/api/v1/users/me`

## Important

The JWT key and database credentials in local development files are placeholders only. For any shared/staging/production environment, move secrets to environment variables / Azure Key Vault and never commit real secrets.
